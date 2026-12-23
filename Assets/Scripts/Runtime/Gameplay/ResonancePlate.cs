using System;
using EchoMaze.Audio;
using EchoMaze.Core;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// A plate that answers a particular kind of sound: a shout, the weak pulse, or any echo with enough
    /// loudness behind it. It is the one object in the game that is solved by aiming a ping rather than by
    /// walking somewhere, and it exists for the resonance trial.
    ///
    /// The plate does not have an echo collider of its own. The wave must reach it through clear air: a
    /// line cast against the echo mask from the ping's origin checks that, and the cone and reach checks
    /// use the same fields the fan used. A plate behind a wall cannot be switched by shouting at the wall.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ResonancePlate : MonoBehaviour
    {
        public event Action<ResonancePlate> Lit;

        EchoDirector director;
        int echoMask;
        SpriteRenderer ring;
        Sprite ringSprite;
        float minLoudness;
        bool requiresFullCircle;
        bool isLit;

        public bool IsLit => isLit;
        public bool RequiresFullCircle => requiresFullCircle;
        public float MinLoudness => minLoudness;

        public void Build(EchoDirector owningDirector, float threshold, bool fullCircleRequired)
        {
            director = owningDirector;
            minLoudness = Mathf.Clamp01(threshold);
            requiresFullCircle = fullCircleRequired;
            echoMask = LayerMask.GetMask("EchoTarget");
            BuildRing();

            if (director != null)
            {
                director.PingEmitted += OnPing;
            }
        }

        void OnPing(PingRecord ping)
        {
            if (isLit || ping == null || !ping.Allocated)
            {
                return;
            }

            if (requiresFullCircle && !ping.fullCircle)
            {
                return;
            }

            Vector2 here = transform.position;
            float distance = Vector2.Distance(ping.origin, here);
            if (distance > ping.radius || ping.loudness < minLoudness)
            {
                return;
            }

            if (!ping.fullCircle && distance > 1e-4f)
            {
                Vector2 aim = new Vector2(Mathf.Cos(ping.aimAngleRad), Mathf.Sin(ping.aimAngleRad));
                if (Vector2.Angle(here - ping.origin, aim) > ping.coneHalfRad * Mathf.Rad2Deg)
                {
                    return;
                }
            }

            if (distance > 1e-3f)
            {
                RaycastHit2D hit = Physics2D.Linecast(ping.origin, here, echoMask);
                if (hit.collider != null && hit.distance < distance - 0.05f)
                {
                    return;
                }
            }

            Light();
        }

        void Light()
        {
            isLit = true;
            if (ring != null)
            {
                ring.enabled = true;
                ring.color = new Color(0.62f, 0.93f, 0.88f, 0.9f);
            }

            SoundBoard.PlayAt(SoundId.Resonance, transform.position, 0.75f);
            Lit?.Invoke(this);
        }

        public void ResetRun()
        {
            isLit = false;
            if (ring != null)
            {
                ring.enabled = true;
                ring.color = new Color(0.62f, 0.93f, 0.88f, 0.16f);
            }
        }

        void BuildRing()
        {
            if (ring != null)
            {
                return;
            }

            var go = new GameObject("Plate ring");
            go.transform.SetParent(transform, false);
            ring = go.AddComponent<SpriteRenderer>();
            ringSprite = BuildRingSprite();
            ring.sprite = ringSprite;
            ring.sortingLayerName = "Echo";
            ring.sortingOrder = -5;
            ring.color = new Color(0.62f, 0.93f, 0.88f, 0.16f);
            ring.enabled = true;
            go.transform.localScale = Vector3.one * 0.55f;
        }

        static Sprite BuildRingSprite()
        {
            const int edge = 48;
            var texture = new Texture2D(edge, edge, TextureFormat.RGBA32, false);
            float centre = (edge - 1) * 0.5f;
            for (int y = 0; y < edge; y++)
            {
                for (int x = 0; x < edge; x++)
                {
                    float dx = (x - centre) / centre;
                    float dy = (y - centre) / centre;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.72f) / 0.16f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, edge, edge), new Vector2(0.5f, 0.5f), edge);
        }

        void OnDestroy()
        {
            if (director != null)
            {
                director.PingEmitted -= OnPing;
            }

            if (ringSprite != null)
            {
                if (ringSprite.texture != null)
                {
                    Destroy(ringSprite.texture);
                }

                Destroy(ringSprite);
            }
        }
    }
}
