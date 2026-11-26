using System.Collections.Generic;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// A volume of close air: a pump room, a waterfall, a broken vent. Hearing through it is attenuated,
    /// and Listen mode is masked while the player stands inside it. It is deliberately not a noisy floor:
    /// the floor reports a step, this masks what can be heard.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NoiseZone : MonoBehaviour
    {
        static readonly List<NoiseZone> Active = new List<NoiseZone>();

        [SerializeField] Bounds area;

        public Bounds Area => area;

        public void Build(Vector2 centre, Vector2 size)
        {
            area = new Bounds(centre, new Vector3(size.x, size.y, 1f));
        }

        void OnEnable() => Active.Add(this);

        void OnDisable() => Active.Remove(this);

        public bool Contains(Vector2 position) => area.Contains(position);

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
    }
}
