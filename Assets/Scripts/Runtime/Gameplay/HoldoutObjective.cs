using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// "Stay in the ring until the room gives up." The clock only runs while the body is inside the zone,
    /// so leaving is not a reset — it is a pause the player chose, with a creature still looking. When the
    /// clock completes the room's doors open.
    ///
    /// The state is a <see cref="HoldoutClock"/> so the tuning rule is testable without waiting a minute.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HoldoutObjective : MonoBehaviour
    {
        Player player;
        LevelSession session;
        Door[] doors;
        Bounds area;
        HoldoutClock clock;
        SpriteRenderer ring;
        Sprite ringSprite;
        int lastPrinted = int.MinValue;
        bool lastInside;

        public bool IsComplete => clock != null && clock.Complete;
        public Bounds Area => area;

        public void Build(Player watched, LevelSession owningSession, Bounds holdoutArea, float seconds,
                          Door[] linkedDoors)
        {
            player = watched;
            session = owningSession;
            area = holdoutArea;
            doors = linkedDoors ?? new Door[0];
            clock = new HoldoutClock(seconds);
            BuildRing();
            Announce();
        }

        /// <summary>
        /// A chalk circle on the floor. The holdout is the one objective that needs to be found before it
        /// can be held; a completely invisible ring would turn the trial into a search of a black room.
        /// It is faint, and it never reveals a wall.
        /// </summary>
        void BuildRing()
        {
            var go = new GameObject("Holdout ring");
            go.transform.SetParent(transform, false);
            go.transform.position = area.center;
            ring = go.AddComponent<SpriteRenderer>();
            ringSprite = BuildRingSprite();
            ring.sprite = ringSprite;
            ring.sortingLayerName = "Echo";
            ring.sortingOrder = -7;
            ring.color = new Color(0.5f, 0.92f, 0.94f, 0.12f);
            go.transform.localScale = new Vector3(area.size.x, area.size.y, 1f);
        }

        static Sprite BuildRingSprite()
        {
            const int edge = 96;
            var texture = new Texture2D(edge, edge, TextureFormat.RGBA32, false);
            float centre = (edge - 1) * 0.5f;
            for (int y = 0; y < edge; y++)
            {
                for (int x = 0; x < edge; x++)
                {
                    float dx = (x - centre) / centre;
                    float dy = (y - centre) / centre;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) / 0.06f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, edge, edge), new Vector2(0.5f, 0.5f), edge);
        }

        void OnDestroy()
        {
            if (ringSprite != null)
            {
                if (ringSprite.texture != null)
                {
                    Destroy(ringSprite.texture);
                }

                Destroy(ringSprite);
            }
        }

        void Update()
        {
            if (player == null || session == null || clock == null || clock.Complete || !player.IsAlive)
            {
                return;
            }

            bool inside = area.Contains(player.Position);
            if (inside)
            {
                clock.Tick(Time.deltaTime);
                if (clock.Complete)
                {
                    Complete();
                    return;
                }
            }

            int remaining = clock.RemainingSeconds;
            if (remaining != lastPrinted || inside != lastInside)
            {
                lastPrinted = remaining;
                lastInside = inside;
                session.SetObjective((inside ? "hold " : "enter the ring · ") + remaining + "s");
            }
        }

        void Complete()
        {
            for (int i = 0; i < doors.Length; i++)
            {
                doors[i]?.SetOpen(true);
            }

            session.Notice("the room has had enough. the way out is open");
            session.SetObjective("the way out is open");
        }

        void Announce()
        {
            if (session == null || clock == null)
            {
                return;
            }

            lastPrinted = clock.RemainingSeconds;
            lastInside = player != null && area.Contains(player.Position);
            session.SetObjective((lastInside ? "hold " : "enter the ring · ") + lastPrinted + "s");
        }

        public void ResetRun()
        {
            clock?.Reset();
            lastPrinted = int.MinValue;
            lastInside = false;
            Announce();
        }
    }
}
