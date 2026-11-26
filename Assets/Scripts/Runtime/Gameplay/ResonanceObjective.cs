using System.Collections.Generic;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// All the plates in a resonance room, the count they add up to, and the door they open. The plates
    /// decide when they are hit; this class only counts them and says so on the HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ResonanceObjective : MonoBehaviour
    {
        readonly List<ResonancePlate> plates = new List<ResonancePlate>();
        LevelSession session;
        Door[] doors;
        bool complete;

        public int Total => plates.Count;
        public int LitCount { get; private set; }
        public bool IsComplete => complete;

        public void Build(List<ResonancePlate> roomPlates, LevelSession owningSession, Door[] linkedDoors)
        {
            plates.Clear();
            session = owningSession;
            doors = linkedDoors ?? new Door[0];
            if (roomPlates != null)
            {
                plates.AddRange(roomPlates);
            }

            LitCount = 0;
            complete = false;
            foreach (ResonancePlate plate in plates)
            {
                if (plate != null)
                {
                    plate.Lit += OnPlateLit;
                }
            }

            Announce();
        }

        void OnPlateLit(ResonancePlate plate)
        {
            LitCount = 0;
            foreach (ResonancePlate candidate in plates)
            {
                if (candidate != null && candidate.IsLit)
                {
                    LitCount++;
                }
            }

            if (LitCount >= plates.Count && plates.Count > 0)
            {
                Complete();
                return;
            }

            session?.Notice("a plate answers");
            Announce();
        }

        void Complete()
        {
            complete = true;
            for (int i = 0; i < doors.Length; i++)
            {
                doors[i]?.SetOpen(true);
            }

            session?.Notice("the room rings open");
            session?.SetObjective("the way out is open");
        }

        void Announce()
        {
            if (session != null)
            {
                session.SetObjective("plates " + LitCount + " / " + plates.Count);
            }
        }

        public void ResetRun()
        {
            LitCount = 0;
            complete = false;
            foreach (ResonancePlate plate in plates)
            {
                plate?.ResetRun();
            }

            Announce();
        }

        void OnDestroy()
        {
            foreach (ResonancePlate plate in plates)
            {
                if (plate != null)
                {
                    plate.Lit -= OnPlateLit;
                }
            }
        }
    }
}
