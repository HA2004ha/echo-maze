using EchoMaze.Core;
using EchoMaze.Data;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// Listen mode's visual half: while Ctrl is held, the player does not speak, but the room does. Enemies
    /// in range answer with a warm ripple whose size and brightness carry their suspicion; standing still
    /// makes the ripple disappear. Landmarks answer with a steady cool ripple. A noise zone masks both.
    ///
    /// The ripples are not pings and not noise events: <see cref="EchoDirector.EmitRipple"/> only draws a
    /// ring, so nothing in the dark can hear the player using this.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ListenField : MonoBehaviour
    {
        [SerializeField] Player player;
        [SerializeField] EchoDirector director;

        float nextPulse;

        public int LastPulseCount { get; private set; }
        public bool IsMasked { get; private set; }

        public void Build(Player watched, EchoDirector owningDirector)
        {
            player = watched;
            director = owningDirector;
        }

        void Update()
        {
            if (player == null || director == null || director.Profile == null || !player.IsListening)
            {
                LastPulseCount = 0;
                IsMasked = false;
                return;
            }

            IsMasked = NoiseZone.AnyContains(player.Position);
            if (IsMasked)
            {
                LastPulseCount = 0;
                return;
            }

            if (Time.time < nextPulse)
            {
                return;
            }

            EchoTuningProfile profile = director.Profile;
            nextPulse = Time.time + profile.listenPulseInterval;
            LastPulseCount = 0;

            Vector2 here = player.Position;
            Crawler[] crawlers = FindObjectsByType<Crawler>(FindObjectsInactive.Exclude);
            foreach (Crawler crawler in crawlers)
            {
                if (crawler == null || !crawler.IsMoving)
                {
                    continue;
                }

                float distance = Vector2.Distance(here, crawler.Position);
                if (distance > profile.listenRadius)
                {
                    continue;
                }

                float suspicion = Mathf.Clamp01(crawler.Suspicion);
                float radius = profile.listenEnemyRadius * (0.75f + 0.55f * suspicion);
                Color color = profile.creatureArcColor;
                color.a = Mathf.Clamp01(profile.listenEnemyAlpha + 0.35f * suspicion);
                director.EmitRipple(crawler.Position, color, radius, profile.listenRippleSeconds);
                LastPulseCount++;
            }

            SoundLandmark[] landmarks = FindObjectsByType<SoundLandmark>(FindObjectsInactive.Exclude);
            foreach (SoundLandmark landmark in landmarks)
            {
                if (landmark == null)
                {
                    continue;
                }

                Vector2 at = landmark.transform.position;
                if (Vector2.Distance(here, at) > profile.listenRadius)
                {
                    continue;
                }

                Color color = landmark.Color;
                color.a = profile.listenLandmarkAlpha;
                director.EmitRipple(at, color, landmark.Radius, profile.listenRippleSeconds);
                LastPulseCount++;
            }
        }
    }
}
