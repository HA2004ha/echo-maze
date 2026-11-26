using EchoMaze.Audio;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>
    /// A stationary sound worth knowing about: the exit, a sanctuary, a pipe. It is not a noise event and
    /// nothing can hear it; in Listen mode it becomes a cool, steady ripple, the third colour in the
    /// game's vocabulary (cyan wave, warm creature, cool landmark).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SoundLandmark : MonoBehaviour
    {
        [SerializeField] Color color = new Color(0.54f, 0.63f, 0.72f, 1f);
        [SerializeField, Min(0.1f)] float radius = 1.1f;
        [SerializeField] string label = "landmark";
        [SerializeField, Min(0.5f)] float humInterval = 4f;
        [SerializeField, Range(0f, 1f)] float humVolume = 0.28f;

        float nextHum;

        public Color Color => color;
        public float Radius => radius;
        public string Label => label;

        public void Build(Color tint, float rippleRadius, string name = "landmark")
        {
            color = tint;
            radius = Mathf.Max(0.1f, rippleRadius);
            label = name;
            nextHum = Time.time + humInterval * Random.Range(0.75f, 1.25f);
        }

        void Update()
        {
            if (Time.time < nextHum)
            {
                return;
            }

            nextHum = Time.time + humInterval;
            SoundBoard.PlayAt(SoundId.Landmark, transform.position, humVolume);
        }
    }
}
