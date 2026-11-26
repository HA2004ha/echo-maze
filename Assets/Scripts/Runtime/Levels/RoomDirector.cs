using EchoMaze.Gameplay;
using UnityEngine;

namespace EchoMaze.Levels
{
    /// <summary>
    /// Frames one room at a time. A maze asks the camera to follow the body through a warren; a chain of
    /// quarters asks it to show the chamber the body is in, so the room itself is the unit of space.
    ///
    /// The zones are built from the map's room letters by <see cref="MazeLevel"/>. Nothing here changes
    /// movement or the wave: it changes what the player sees of the room they are already standing in.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoomDirector : MonoBehaviour
    {
        Player player;
        PlayerCameraRig rig;
        RoomZone[] zones;
        int current = -1;

        public string CurrentRoom => current >= 0 && current < zones.Length ? zones[current].Id : "";

        public void Build(Player watched, PlayerCameraRig cameraRig, RoomZone[] roomZones)
        {
            player = watched;
            rig = cameraRig;
            zones = roomZones ?? new RoomZone[0];
        }

        void Start()
        {
            // The body is placed by MazeLevel.Awake; Start is the first frame the room is known.
            Track(force: true);
        }

        void Update()
        {
            Track(force: false);
        }

        void Track(bool force)
        {
            if (player == null || rig == null || zones == null || zones.Length == 0)
            {
                return;
            }

            int found = -1;
            float bestArea = float.PositiveInfinity;
            Vector2 position = player.Position;
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] == null || !zones[i].Contains(position))
                {
                    continue;
                }

                float area = zones[i].Area.size.x * zones[i].Area.size.y;
                if (area < bestArea)
                {
                    bestArea = area;
                    found = i;
                }
            }

            if (!force && found == current)
            {
                return;
            }

            current = found;
            if (found < 0)
            {
                return;
            }

            Bounds room = zones[found].Area;
            Camera camera = Camera.main;
            float aspect = camera != null ? Mathf.Max(0.1f, camera.aspect) : 16f / 9f;
            float size = Mathf.Max(room.size.y * 0.5f, room.size.x * 0.5f / aspect) + 0.9f;
            rig.SetFrame(room, Mathf.Clamp(size, 3.5f, 9f));
        }
    }
}
