using UnityEngine;

namespace EchoMaze.Levels
{
    /// <summary>
    /// One named chamber of a room-chain level. The letter in the map is the room's identity; the bounds
    /// are the floor it owns. A zone is not a collider and listens to nothing: it is the answer to "which
    /// room is the body standing in", and <see cref="RoomDirector"/> is the only reader.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoomZone : MonoBehaviour
    {
        [SerializeField] string id = "A";
        [SerializeField] Bounds area;

        public string Id => id;
        public Bounds Area => area;

        public void Build(char roomId, Bounds roomArea)
        {
            id = roomId.ToString();
            area = roomArea;
        }

        public bool Contains(Vector2 position) => area.Contains(position);
    }
}
