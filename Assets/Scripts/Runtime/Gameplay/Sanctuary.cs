using System.Collections.Generic;
using EchoMaze.Audio;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// A sanctuary: the room that saves the run. Entering it moves the checkpoint, and the GDD's other two
    /// promises — enemies stop at the threshold, and the player can ping freely inside — are read by the
    /// enemy systems from here (week 4) rather than duplicated in this class.
    ///
    /// One-hit death with no checkpoint is the reason this exists at all: without it, dying at the far end
    /// of a maze sends the player back to the beginning of the thing they were trying to escape, which
    /// teaches nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Sanctuary : MonoBehaviour
    {
        static readonly List<Sanctuary> Active = new List<Sanctuary>();

        Player player;
        LevelSession session;
        Bounds area;
        bool inside;

        public Bounds Area => area;

        void OnEnable() => Active.Add(this);

        void OnDisable() => Active.Remove(this);

        public void Build(Player watched, LevelSession owningSession, Vector2 centre, Vector2 size)
        {
            player = watched;
            session = owningSession;
            area = new Bounds(centre, size);
        }

        /// <summary>True when a player is standing in any sanctuary: enemies give up at the threshold.</summary>
        public static bool AnyContains(Vector2 position)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                if (Active[i] != null && Active[i].area.Contains(position))
                {
                    return true;
                }
            }

            return false;
        }

        void Update()
        {
            if (player == null || session == null || !player.IsAlive)
            {
                return;
            }

            bool nowInside = area.Contains(player.Position);
            if (nowInside && !inside)
            {
                session.SetCheckpoint(player.Position);

                // Crossing the threshold is the one safe sound in the game, and it has to be its own sound:
                // the HUD line says it, but a player reading the room with their ears cannot see the HUD.
                SoundBoard.PlayAt(SoundId.Sanctuary, player.Position, 0.7f);
            }

            inside = nowInside;
        }

        public bool Contains(Vector2 position) => area.Contains(position);
    }
}
