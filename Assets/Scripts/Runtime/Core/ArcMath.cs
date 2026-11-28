using System;
using EchoMaze.Data;
using UnityEngine;

namespace EchoMaze.Core
{
    /// <summary>
    /// The arc math from the GDD, kept free of MonoBehaviour and scene access so EditMode tests
    /// can pin the behaviour that makes the wave readable.
    ///
    /// r_k(theta) = R_k + A_k * (d(theta) - d_min), with R_k = R_0 - waveSpeed * age.
    /// </summary>
    public static class ArcMath
    {
        public static float PingRadius(float loudness, EchoTuningProfile profile)
        {
            float t = Mathf.Pow(Mathf.Clamp01(loudness), profile.radiusLoudnessExponent);
            return Mathf.Lerp(profile.minRadius, profile.maxRadius, t);
        }

        /// <summary>
        /// How far a noise carries in open air: the GDD's H = rho * R(L), i.e. the same loudness that sets
        /// the visible reach also sets the radius an enemy can hear it from. Walls, closed doors, noise
        /// zones and hollows are applied by <see cref="NoiseHearing"/>; this is the number it starts from.
        /// </summary>
        public static float HearingRadius(float loudness, EchoTuningProfile profile) =>
            profile.rho * PingRadius(loudness, profile);

        /// <summary>
        /// The charge curve of the manual echo: a quick tap gives manualEchoLoudness, holding Space for
        /// manualChargeSeconds gives a full shout. Pure, so the cost of a panic tap is a number in a test
        /// rather than something only a playtest can notice.
        /// </summary>
        public static float ManualLoudness(float heldSeconds, EchoTuningProfile profile) =>
            Mathf.Clamp01(Mathf.Lerp(profile.manualEchoLoudness, 1f,
                       Mathf.Clamp01(heldSeconds / Mathf.Max(0.01f, profile.manualChargeSeconds))));

        public static int RayCount(float loudness, EchoTuningProfile profile)
        {
            int rays = Mathf.RoundToInt(Mathf.Lerp(profile.minRays, profile.maxRays, Mathf.Clamp01(loudness)));
            rays = Mathf.Max(3, rays);

            // Odd, so the centre of the cone is always sampled by a ray and not only from its two
            // sides: a pillar straight ahead must not come back as two symmetric bumps.
            rays |= 1;
            return Mathf.Min(rays, profile.CapacityRays);
        }

        /// <summary>
        /// How far one arc has travelled home, 0 at emission and 1 when it has arrived at the player.
        ///
        /// This is the one number the shape is drawn from, and it replaces "carrier radius = reach - speed *
        /// age". That formula drew the measured surface translated outward by the ping's *reach*, so in a
        /// two-metre corridor every arc was the corridor's own outline hanging two to five metres out in the
        /// dark, off-screen on a shout, touching the real walls only at the instant it faded out. An arc is a
        /// measurement of a surface, so it has to be drawn on that surface; progress is what animates it.
        /// </summary>
        public static float Collapse(float age, float lifeSeconds) =>
            lifeSeconds > 0f ? Mathf.Clamp01(Mathf.Max(0f, age) / lifeSeconds) : 1f;

        /// <summary>
        /// Age of arc k in a train. The carrier leaves at age 0 and every following arc is born
        /// arcInterval later, which is what turns one ring into a wave with a front.
        /// </summary>
        public static float ArcAge(float age, int arcIndex, float arcInterval) => age - arcIndex * arcInterval;

        /// <summary>
        /// Seconds a single arc lives: the time the returning front needs to cross the ping's reach. Measured
        /// from the reach and not from the nearest hit, because that is what makes a wave in a tight corridor
        /// readable at all — a train timed from a wall one metre away is over in a seventh of a second.
        /// </summary>
        public static float ArcLife(float radius0, float waveSpeed, float rKill) =>
            waveSpeed > 0f ? Mathf.Max(0f, (radius0 - rKill) / waveSpeed) : 0f;

        /// <summary>
        /// Seconds the whole train is on screen. Longer than one arc by the stagger of the later arcs,
        /// otherwise the ping is retired while its innermost arc is still travelling.
        /// </summary>
        public static float TrainLife(float radius0, float waveSpeed, float rKill, int arcsPerPing, float arcInterval) =>
            ArcLife(radius0, waveSpeed, rKill) + Mathf.Max(0, arcsPerPing - 1) * Mathf.Max(0f, arcInterval);

        /// <summary>
        /// Radius of the outward cue emitted with a ping: the sound leaving the player and reaching the
        /// nearest surface the fan measured, at the measured distance. It stops there instead of running
        /// on into the dark, because a cue that passes the wall it was sent at says nothing about it.
        /// </summary>
        public static float EmissionRadius(float age, float waveSpeed, float nearestHit) =>
            Mathf.Min(Mathf.Max(0f, age) * Mathf.Max(0f, waveSpeed), Mathf.Max(0f, nearestHit));

        public static bool HasEmissionPulse(float age, EchoTuningProfile profile) =>
            profile.emissionPulseSeconds > 0f && age <= profile.emissionPulseSeconds;

        /// <summary>Fades the emission cue out over its own window, independent of the arc curve.</summary>
        public static float EmissionAlpha(float age, EchoTuningProfile profile)
        {
            if (profile.emissionPulseSeconds <= 0f)
            {
                return 0f;
            }

            float t = Mathf.Clamp01(age / profile.emissionPulseSeconds);
            return (1f - t) * (1f - t);
        }

        /// <summary>
        /// r(θ,t) = lerp(d(θ), rKill, t): the surface a ray measured, sliding straight home to the player.
        ///
        /// At emission the arc *is* the room's outline, at the distances it was measured at, so a player can
        /// read a corner where the corner is. As t grows every sample moves inward along its own ray and the
        /// whole outline converges onto the player, which is the "coming back" the GDD asks for; a nearer
        /// surface therefore arrives first, and the far end of the room is the last thing still travelling.
        /// </summary>
        public static float SampleRadius(float hitDistance, float collapse, float rKill) =>
            Mathf.Lerp(hitDistance, rKill, Mathf.Clamp01(collapse));

        /// <summary>
        /// Angular spacing of a fan's rays. A cone puts its first and last ray exactly on the edges, so
        /// it divides the span by rays-1; a full circle must not sample the same bearing twice, or the
        /// closing segment degenerates and the ring shows a seam.
        /// </summary>
        public static float AngleStep(PingRecord ping)
        {
            if (ping.rayCount <= 1)
            {
                return 0f;
            }

            return ping.fullCircle
                ? Mathf.PI * 2f / ping.rayCount
                : 2f * ping.coneHalfRad / (ping.rayCount - 1);
        }

        public static float SampleAngle(PingRecord ping, int i)
        {
            if (ping.rayCount <= 1)
            {
                return ping.aimAngleRad;
            }

            float start = ping.fullCircle ? ping.aimAngleRad - Mathf.PI : ping.aimAngleRad - ping.coneHalfRad;
            return start + AngleStep(ping) * i;
        }

        public static Vector2 Polar(Vector2 origin, float angleRad, float radius) =>
            origin + new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * radius;

        public static float Alpha(float age, float lifeSeconds, AnimationCurve curve)
        {
            if (curve == null || curve.length == 0)
            {
                return 1f;
            }

            float t = lifeSeconds > 0f ? Mathf.Clamp01(age / lifeSeconds) : 1f;
            return Mathf.Clamp01(curve.Evaluate(t));
        }

        /// <summary>
        /// A ray that missed everything means "no information", not "far surface", so it must break
        /// the polyline instead of stretching it to the edge of the cone.
        /// </summary>
        public static bool HasReflection(PingRecord ping, int i) =>
            i >= 0 && i < ping.rayCount && ping.amp != null && ping.amp[i] > 0f &&
            !float.IsPositiveInfinity(ping.d[i]) && !float.IsNaN(ping.d[i]);
    }
}
