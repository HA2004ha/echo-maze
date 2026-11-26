using EchoMaze.Core;
using EchoMaze.Data;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// Touch marks: when the body meets a wall, a dim short segment of that wall flashes at the contact
    /// point and fades in about half a second (GDD 3.0: "the player must not be forced to ping for every
    /// step").
    ///
    /// Drawn from a small pool of sprites rather than from the wave mesh: a mark belongs to a place on a
    /// wall, not to the ping that happened to be in the air, so it has to outlive that ping and stay put
    /// while the arcs collapse past it.
    ///
    /// "At the contact point" means the contact point *of the drawn body*, not of the hitbox: the figure is
    /// wider than the collider it stands in, so a mark placed where physics says the shapes meet is drawn
    /// across the character's torso. <see cref="Flash"/> pushes it out of the silhouette and into the wall.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TouchMarks : MonoBehaviour
    {
        [Tooltip("Seconds a mark takes to fade. The GDD's number.")]
        [Range(0.1f, 2f)] [SerializeField] float fadeSeconds = 0.5f;
        [Tooltip("World size of the dash: long along the wall, thin into it. One world unit is about ninety " +
                 "pixels in the blockout camera, so this is roughly 63 by 8 pixels.")]
        [SerializeField] Vector2 dashSize = new Vector2(0.7f, 0.09f);
        [Tooltip("How far the dash is pushed past the surface, away from the body that touched it. The " +
                 "player hitbox reaches 0.25 m from its centre and the drawn figure 0.447 m (2289 of a 4096 " +
                 "canvas at PPU 2560), so the contact point physics reports sits 18-22 screen pixels inside " +
                 "the torso. 0.24 = that overhang (0.197) plus half the dash's thickness (0.045), which lands " +
                 "the dash's near edge on the silhouette. One number for poses that are not one width: the " +
                 "side profile is only 1514 px, so facing a wall sideways the dash floats ~17 px off the " +
                 "body. Re-measure whenever the player art or the collider radius changes.")]
        [SerializeField, Range(0f, 0.6f)] float silhouetteClearance = 0.24f;
        [Tooltip("Marks sit below the wave in brightness: they tell you where a wall is, not what it is.")]
        [SerializeField] Color markColor = new Color(0.498f, 0.914f, 0.941f, 0.5f);

        [Tooltip("Marks kept on the wall at once. A bump is one mark, so this only has to survive a player " +
                 "dragging themselves along a corridor.")]
        [SerializeField, Range(2, 24)] int poolSize = 10;

        [Tooltip("Where touched walls are remembered for good. Optional: without it the marks still flash.")]
        [SerializeField] WallMemoryView memory;

        const int SpriteEdge = 32;

        SpriteRenderer[] pool;
        float[] expiresAt;
        float[] startAlpha;
        Sprite dash;
        int cursor;
        int enemyLayer;

        void Awake()
        {
            dash = BuildDash();
            enemyLayer = LayerMask.NameToLayer("Enemy");

            pool = new SpriteRenderer[Mathf.Max(2, poolSize)];
            expiresAt = new float[pool.Length];
            startAlpha = new float[pool.Length];

            for (int i = 0; i < pool.Length; i++)
            {
                var child = new GameObject("Mark_" + i);
                child.transform.SetParent(transform, false);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sprite = dash;
                renderer.sortingLayerName = "Echo";
                renderer.enabled = false;
                pool[i] = renderer;
            }
        }

        void Update()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                SpriteRenderer renderer = pool[i];
                if (!renderer.enabled)
                {
                    continue;
                }

                float remaining = (expiresAt[i] - Time.time) / Mathf.Max(0.01f, fadeSeconds);
                if (remaining <= 0f)
                {
                    renderer.enabled = false;
                    continue;
                }

                Color color = markColor;
                color.a = startAlpha[i] * remaining;
                renderer.color = color;
            }
        }

        /// <summary>
        /// Flashes a mark where a body touched a surface, laid out along the surface rather than across it.
        /// The mark goes on the far side of the contact from <paramref name="bodyCenter"/>, which is the
        /// only direction that is true for a flat wall, a corner and a rotated box at once.
        /// </summary>
        public void Flash(Vector2 contactPoint, Vector2 surfaceNormal, Vector2 bodyCenter)
        {
            if (surfaceNormal.sqrMagnitude < 1e-6f)
            {
                return;
            }

            // Vector2.normalized of a zero vector is zero, so a mark flashed without a body to clear is
            // simply placed where it was asked for.
            Vector2 awayFromBody = contactPoint - bodyCenter;
            Vector2 point = contactPoint + awayFromBody.normalized * silhouetteClearance;

            int index = cursor;
            cursor = (cursor + 1) % pool.Length;
            SpriteRenderer renderer = pool[index];

            renderer.enabled = true;
            renderer.transform.position = new Vector3(point.x, point.y, 0f);
            renderer.transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(surfaceNormal.y, surfaceNormal.x) * Mathf.Rad2Deg - 90f);
            renderer.transform.localScale = new Vector3(dashSize.x, dashSize.y, 1f);
            startAlpha[index] = markColor.a;
            expiresAt[index] = Time.time + fadeSeconds;
        }

        /// <summary>
        /// Remembers the wall at a contact: a line along the contact tangent, centred on the point physics
        /// reports (the real surface, unlike <see cref="Flash"/>, which pushes its dash out of the body).
        /// Called on enter and on stay, so sliding along a wall keeps extending one line. Creatures are
        /// not walls: the Enemy layer, or an <see cref="EchoSurface"/> of kind Crawler or Spike, is ignored.
        /// </summary>
        public void Remember(Collider2D other, Vector2 contactPoint, Vector2 surfaceNormal)
        {
            if (memory == null || other == null || other.gameObject.layer == enemyLayer ||
                surfaceNormal.sqrMagnitude < 1e-6f)
            {
                return;
            }

            if (other.TryGetComponent(out EchoSurface surface) &&
                (surface.kind == SurfaceKind.Crawler || surface.kind == SurfaceKind.Spike))
            {
                return;
            }

            // Walls are axis-aligned boxes: a contact at a corner reports a diagonal normal, and a line drawn
            // along that tangent sticks out of the wall in a star. Snap to the face the contact is nearer
            // to and clip the line to the box, so the memory follows the wall and stops at its end.
            if (other is BoxCollider2D)
            {
                bool verticalFace = Mathf.Abs(surfaceNormal.x) > Mathf.Abs(surfaceNormal.y);
                Bounds box = other.bounds;
                Vector2 onFace = contactPoint;
                if (verticalFace)
                {
                    onFace.x = Mathf.Abs(contactPoint.x - box.min.x) < Mathf.Abs(contactPoint.x - box.max.x)
                        ? box.min.x : box.max.x;
                }
                else
                {
                    onFace.y = Mathf.Abs(contactPoint.y - box.min.y) < Mathf.Abs(contactPoint.y - box.max.y)
                        ? box.min.y : box.max.y;
                }

                memory.Remember(onFace, verticalFace ? Vector2.up : Vector2.right, box);
                return;
            }

            memory.Remember(contactPoint, new Vector2(-surfaceNormal.y, surfaceNormal.x));
        }

        /// <summary>Marks still on the wall. Read by the tests and by the debug window.</summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < pool.Length; i++)
                {
                    if (pool[i].enabled)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        void OnDestroy()
        {
            // The dash is a runtime texture, so it is this component's to free. A scene load otherwise
            // leaves one 32x32 texture per room in memory for the rest of the process.
            if (dash == null)
            {
                return;
            }

            if (dash.texture != null)
            {
                Destroy(dash.texture);
            }

            Destroy(dash);
        }

        /// <summary>
        /// Generated, not imported: this is a line, not art, and the alternative is a scene reference to a
        /// texture that has to be shipped and re-imported for the sake of one soft rectangle. (A runtime
        /// sprite could never be *saved* into a scene, which is the week-1 lesson this does not violate:
        /// nothing here is serialised.)
        /// </summary>
        static Sprite BuildDash()
        {
            var texture = new Texture2D(SpriteEdge, SpriteEdge, TextureFormat.RGBA32, false);
            float centre = (SpriteEdge - 1) * 0.5f;
            for (int y = 0; y < SpriteEdge; y++)
            {
                for (int x = 0; x < SpriteEdge; x++)
                {
                    float along = Mathf.Clamp01(1f - Mathf.Abs(x - centre) / centre);
                    float across = Mathf.Clamp01(1f - Mathf.Abs(y - centre) / (SpriteEdge * 0.22f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, along * along * across * across));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, SpriteEdge, SpriteEdge),
                                 new Vector2(0.5f, 0.5f), SpriteEdge);
        }
    }
}
