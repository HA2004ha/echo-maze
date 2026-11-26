using EchoMaze.Audio;
using EchoMaze.Core;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// A wheel in the wall. Turning it opens the room's doors, and turning it is loud: the room hears the
    /// player solve it. It exists for room-chain levels, where a chain of chambers needs one object that
    /// turns "I have seen all the rooms" into "I can leave".
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Valve : MonoBehaviour, IInteractable
    {
        EchoDirector director;
        Player player;
        LevelSession session;
        Door[] doors;
        bool used;

        public bool WasUsed => used;
        public string Prompt => used ? "" : "E   TURN THE VALVE";

        public void Build(EchoDirector owningDirector, Player owningPlayer, LevelSession owningSession,
                          Door[] linkedDoors)
        {
            director = owningDirector;
            player = owningPlayer;
            session = owningSession;
            doors = linkedDoors ?? new Door[0];
            used = false;
        }

        public bool CanInteract(Player interactor) => !used;

        public void Interact(Player interactor)
        {
            if (used)
            {
                return;
            }

            used = true;
            for (int i = 0; i < doors.Length; i++)
            {
                doors[i]?.SetOpen(true);
            }

            // The wheel is the loudest thing the player can choose to do, and it is the whole cost of the
            // room: every creature that can hear the engine room comes to it.
            if (director != null)
            {
                director.ReportNoise(transform.position, 0.75f, NoiseKind.Valve);
            }

            SoundBoard.PlayAt(SoundId.DoorOpen, transform.position, 1f);
            session?.Notice("the valve turns. something in the room turns with it");
            session?.SetObjective("the way out is open");
        }

        public void ResetRun()
        {
            used = false;
            session?.SetObjective("find the valve");
        }
    }
}
