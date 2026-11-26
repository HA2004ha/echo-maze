using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// The arithmetic of a holdout: a duration, the seconds survived, and a countdown. No Unity time and no
    /// scene, so the rule can be tested without waiting a minute in Play Mode.
    /// </summary>
    public sealed class HoldoutClock
    {
        float duration;
        float elapsed;

        public HoldoutClock(float seconds)
        {
            Reset(seconds);
        }

        public float Duration => duration;
        public float Elapsed => elapsed;
        public bool Complete => elapsed >= duration;
        public float Fraction => duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);

        /// <summary>Whole seconds still to hold, rounded up so the last second reads as 1, not 0.</summary>
        public int RemainingSeconds => Mathf.Max(0, Mathf.CeilToInt(duration - elapsed));

        public void Reset(float seconds)
        {
            duration = Mathf.Max(0.1f, seconds);
            elapsed = 0f;
        }

        public void Reset() => elapsed = 0f;

        /// <summary>Adds time, clamped at the duration. Returns true on the frame the clock completes.</summary>
        public bool Tick(float deltaSeconds)
        {
            if (Complete)
            {
                return false;
            }

            elapsed = Mathf.Min(duration, elapsed + Mathf.Max(0f, deltaSeconds));
            return Complete;
        }
    }
}
