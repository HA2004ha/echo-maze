using EchoMaze.Data;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>The public shape of a hunting mind. Movement is the Crawler's job; this is the state.</summary>
    public enum EnemyState
    {
        Patrol,
        Curious,
        Investigate,
        Chase,
        Lost
    }

    /// <summary>
    /// Suspicion, with no colliders and no scene. A heard sound adds perceived loudness; the meter drains;
    /// the thresholds the GDD names (0.3 / 0.6 / 1.0) turn it into the five states. The crawler reads
    /// <see cref="State"/> and walks accordingly.
    ///
    /// The important distinction from the old stub is that a quiet sound at the edge of hearing does not
    /// set the creature walking to it. Suspicion survives between sounds, so a second ping in the same room
    /// is what turns a curious creature into a hunt.
    /// </summary>
    public sealed class EnemyBrain
    {
        readonly EchoTuningProfile profile;

        public EnemyBrain(EchoTuningProfile tuning)
        {
            profile = tuning;
            Reset();
        }

        public EnemyState State { get; private set; }
        public float Suspicion { get; private set; }
        public float SecondsSinceNoise { get; private set; }
        public bool IsHunting => State == EnemyState.Investigate || State == EnemyState.Chase;
        public bool IsChasing => State == EnemyState.Chase;

        public void Reset()
        {
            State = EnemyState.Patrol;
            Suspicion = 0f;
            SecondsSinceNoise = 0f;
        }

        /// <summary>Adds one heard sound, in 0..1 perceived loudness.</summary>
        public void Hear(float perceivedLoudness)
        {
            if (perceivedLoudness <= 0f)
            {
                return;
            }

            Suspicion = Mathf.Clamp01(Suspicion + perceivedLoudness * profile.suspicionGainPerLoudness);
            SecondsSinceNoise = 0f;
            UpdateState();
        }

        /// <summary>
        /// Drains the meter and gives up after the profile's lost window. Returns true on the frame the
        /// creature enters Lost, which is where the give-up cue belongs.
        /// </summary>
        public bool Tick(float deltaSeconds)
        {
            float dt = Mathf.Max(0f, deltaSeconds);
            SecondsSinceNoise += dt;
            if (Suspicion > 0f)
            {
                Suspicion = Mathf.Max(0f, Suspicion - profile.suspicionDrainPerSecond * dt);
            }

            bool wasLost = State == EnemyState.Lost;
            if (SecondsSinceNoise > profile.enemyLostSeconds &&
                (State == EnemyState.Investigate || State == EnemyState.Chase || State == EnemyState.Curious))
            {
                State = EnemyState.Lost;
                return !wasLost;
            }

            if (State == EnemyState.Lost && Suspicion <= 0f)
            {
                State = EnemyState.Patrol;
                return false;
            }

            if (State != EnemyState.Lost)
            {
                UpdateState();
            }

            return false;
        }

        void UpdateState()
        {
            if (Suspicion >= profile.suspicionChase)
            {
                State = EnemyState.Chase;
            }
            else if (Suspicion >= profile.suspicionInvestigate)
            {
                State = EnemyState.Investigate;
            }
            else if (Suspicion >= profile.suspicionCurious)
            {
                State = EnemyState.Curious;
            }
            else if (State != EnemyState.Lost)
            {
                State = EnemyState.Patrol;
            }
        }
    }
}
