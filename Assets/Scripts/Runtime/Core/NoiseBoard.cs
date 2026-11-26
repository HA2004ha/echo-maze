using System;
using EchoMaze.Data;
using EchoMaze.Gameplay;
using UnityEngine;

namespace EchoMaze.Core
{
    /// <summary>What made a noise. The kind is for the listener's friend-or-foe and feedback rules.</summary>
    public enum NoiseKind
    {
        Unknown,
        PlayerPing,
        PlayerPulse,
        PlayerFootstep,
        PlayerBump,
        DoorOpen,
        DoorClose,
        GlassStep,
        CrawlerStep,
        Valve,
        Resonance
    }

    /// <summary>One sound on the board: where, how loud, and what made it.</summary>
    public readonly struct NoiseEvent
    {
        public NoiseEvent(Vector2 position, float loudness, NoiseKind kind)
        {
            Position = position;
            Loudness = Mathf.Clamp01(loudness);
            Kind = kind;
        }

        public Vector2 Position { get; }
        public float Loudness { get; }
        public NoiseKind Kind { get; }
    }

    /// <summary>
    /// The one stream every listener subscribes to. The director emits here; enemies ask
    /// <see cref="Audibility"/> rather than reading the raw event. The occlusion count is the only part
    /// that needs a scene (a line cast); the rule itself is <see cref="NoiseHearing"/>, which the EditMode
    /// suite can test without colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NoiseBoard : MonoBehaviour
    {
        readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        int echoMask;

        public event Action<NoiseEvent> Noise;

        public void Build(int mask)
        {
            echoMask = mask;
        }

        public void Emit(NoiseEvent noise) => Noise?.Invoke(noise);

        /// <summary>
        /// 0..1 perceived loudness for a listener, after walls, closed doors, hollows and the close-air
        /// attenuation. A return of 0 means this listener did not hear the event at all.
        /// </summary>
        public float Audibility(NoiseEvent noise, Vector2 listener, bool chasing, EchoTuningProfile profile,
                                Transform listenerRoot = null)
        {
            if (profile == null)
            {
                return 0f;
            }

            if (Sanctuary.AnyContains(noise.Position) || Sanctuary.AnyContains(listener))
            {
                return 0f;
            }

            Vector2 from = noise.Position;
            float distance = Vector2.Distance(from, listener);
            int walls = 0;
            int doors = 0;
            if (distance > 0.01f)
            {
                int count = Physics2D.LinecastNonAlloc(from, listener, hits, echoMask);
                for (int i = 0; i < count; i++)
                {
                    Collider2D hit = hits[i].collider;
                    if (hit == null)
                    {
                        continue;
                    }

                    // A line cast that ends on the listener's own collider reports that collider at the
                    // endpoint. It is the listener, not a wall between the sound and the listener.
                    if (hits[i].distance >= distance - 0.05f)
                    {
                        continue;
                    }

                    // The creature's own EchoSurface is its body, not architecture; so is the body of the
                    // listener when the collider is a child of its root.
                    if (listenerRoot != null &&
                        (hit.transform == listenerRoot || hit.transform.IsChildOf(listenerRoot) ||
                         listenerRoot.IsChildOf(hit.transform)))
                    {
                        continue;
                    }

                    // Only surfaces the wave reads are architecture. A player or creature collider that
                    // happens to be on the line is not a wall the sound has to cross.
                    EchoSurface surface = hit.GetComponentInParent<EchoSurface>();
                    if (surface == null || surface.kind == SurfaceKind.Crawler || surface.kind == SurfaceKind.Spike)
                    {
                        continue;
                    }

                    if (hit.GetComponentInParent<Door>() != null)
                    {
                        doors++;
                    }
                    else
                    {
                        walls++;
                    }
                }
            }

            bool inHollow = Hollow.AnyContains(from);
            bool inNoiseZone = NoiseZone.AnyContains(listener);
            return NoiseHearing.Audibility(distance, noise.Loudness, walls, doors, inHollow, chasing,
                                           inNoiseZone, profile);
        }

        /// <summary>Convenience for a listener that only needs the scene-free bool.</summary>
        public bool Hears(NoiseEvent noise, Vector2 listener, bool chasing, EchoTuningProfile profile) =>
            Audibility(noise, listener, chasing, profile) > 0f;
    }

    /// <summary>
    /// The hearing rule, with no scene in it. `H = rho * R(L)` is the open-air reach; every wall multiplies
    /// it by a small factor, every closed door by a smaller one, a hollow by its existing cover factor, and
    /// a noise zone by its own. The returned value is perceived loudness, not a radius: a sound at the edge
    /// of its reach is heard faintly, and the suspicion meter should fill slowly there.
    /// </summary>
    public static class NoiseHearing
    {
        public static float EffectiveRadius(float loudness, int walls, int closedDoors, bool madeInHollow,
                                            bool chasing, bool inNoiseZone, EchoTuningProfile profile)
        {
            if (profile == null)
            {
                return 0f;
            }

            float radius = ArcMath.HearingRadius(loudness, profile);
            radius *= Mathf.Pow(Mathf.Clamp01(profile.hearingWallAttenuation), Mathf.Max(0, walls));
            radius *= Mathf.Pow(Mathf.Clamp01(profile.hearingDoorAttenuation), Mathf.Max(0, closedDoors));
            if (inNoiseZone)
            {
                radius *= Mathf.Clamp01(profile.hearingNoiseZoneAttenuation);
            }

            radius *= Hollow.HearingScale(madeInHollow, loudness, chasing, profile);
            return Mathf.Max(0f, radius);
        }

        public static float Audibility(float distance, float loudness, int walls, int closedDoors,
                                       bool madeInHollow, bool chasing, bool inNoiseZone,
                                       EchoTuningProfile profile)
        {
            float radius = EffectiveRadius(loudness, walls, closedDoors, madeInHollow, chasing,
                                           inNoiseZone, profile);
            if (radius <= 0f || distance >= radius)
            {
                return 0f;
            }

            // A sound at the listener is heard at its own loudness; one at the edge of the radius is
            // barely a tick. Linear is deliberate: suspicion should not jump on a distant door.
            return Mathf.Clamp01(loudness * (1f - Mathf.Clamp01(distance / radius)));
        }
    }
}
