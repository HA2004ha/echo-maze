using EchoMaze.Core;
using EchoMaze.Data;
using NUnit.Framework;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// Pins the arc formula from the GDD. These are the only tests that can prove the wave will read
    /// the way the design says it must, and they need neither a scene nor a microphone.
    /// </summary>
    public class ArcMathTests
    {
        EchoTuningProfile profile;

        [SetUp]
        public void SetUp()
        {
            profile = ScriptableObject.CreateInstance<EchoTuningProfile>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(profile);
        }

        static PingRecord MakePing(EchoTuningProfile tuning, params float[] distances)
        {
            var ping = PingRecord.CreatePooled(distances.Length);
            ping.Begin(new Vector2(1f, 2f), 0.8f, 0f, tuning.ConeHalfRad, 6f, 0f, distances.Length, 1234);

            for (int i = 0; i < distances.Length; i++)
            {
                bool hit = !float.IsPositiveInfinity(distances[i]);
                ping.WriteSample(i, distances[i], hit ? 1f : 0f, hit ? SurfaceKind.Plain : SurfaceKind.None, hit);
            }

            return ping;
        }

        [Test]
        public void Arc_StartsOnTheMeasuredSurface()
        {
            // The defect this locks: the arc used to be the measurement translated by the ping's reach, so in
            // a two-metre corridor the room's own outline hung metres away from the room in the dark.
            PingRecord ping = MakePing(profile, 1.2f, 4f, 6f);

            Assert.AreEqual(1.2f, ArcMath.SampleRadius(ping.d[0], 0f, profile.rKill), 1e-5f);
            Assert.AreEqual(4f, ArcMath.SampleRadius(ping.d[1], 0f, profile.rKill), 1e-5f);
            Assert.AreEqual(6f, ArcMath.SampleRadius(ping.d[2], 0f, profile.rKill), 1e-5f,
                "at emission every sample is exactly where its ray hit");
        }

        [Test]
        public void MonotonicInDistance()
        {
            float previous = float.NegativeInfinity;
            for (int i = 1; i <= 20; i++)
            {
                float radius = ArcMath.SampleRadius(i * 0.4f, 0.35f, profile.rKill);
                Assert.Greater(radius, previous, "farther hit must sit farther out, sample " + i);
                previous = radius;
            }
        }

        [Test]
        public void EverySampleArrivesAtThePlayer()
        {
            // Arriving is what makes it a returning wave: at full collapse the whole profile is at rKill,
            // whichever distances it started from.
            foreach (float distance in new[] { 0.6f, 2f, 6.5f })
            {
                Assert.AreEqual(profile.rKill, ArcMath.SampleRadius(distance, 1f, profile.rKill), 1e-5f);
            }

            Assert.AreEqual(profile.rKill, ArcMath.SampleRadius(6.5f, 4f, profile.rKill), 1e-5f,
                "a collapse past 1 must clamp instead of drawing outside the room");
            Assert.AreEqual(6.5f, ArcMath.SampleRadius(6.5f, -1f, profile.rKill), 1e-5f,
                "and a negative one must not push the arc outwards");
        }

        [Test]
        public void NearerSurfaceArrivesFirst()
        {
            // Half-way home, the near wall has covered half of its short trip and the far wall half of its
            // long one, so the near one is closer to the player. That ordering is the read of "coming back".
            float near = ArcMath.SampleRadius(1.5f, 0.5f, profile.rKill);
            float far = ArcMath.SampleRadius(6f, 0.5f, profile.rKill);
            Assert.Less(near, far);
            Assert.AreEqual((1.5f + profile.rKill) * 0.5f, near, 1e-5f);
        }

        [Test]
        public void CollapsesToOrigin_AsAgeGrows()
        {
            float radius0 = 9f;
            float life = ArcMath.ArcLife(radius0, profile.waveSpeed, profile.rKill);

            Assert.AreEqual(0f, ArcMath.Collapse(0f, life), 1e-5f);
            Assert.AreEqual(0.5f, ArcMath.Collapse(life * 0.5f, life), 1e-5f);
            Assert.AreEqual(1f, ArcMath.Collapse(life, life), 1e-5f, "arrived exactly at the end of its life");
            Assert.AreEqual(1f, ArcMath.Collapse(life * 3f, life), 1e-5f, "and no further");
            Assert.AreEqual(1f, ArcMath.Collapse(0.2f, 0f), "a zero life is already home");
        }

        [Test]
        public void AllMisses_ProduceNoSamples_AndNoNaN()
        {
            PingRecord ping = MakePing(profile,
                float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);

            Assert.AreEqual(0, ping.ValidSampleCount);
            Assert.AreEqual(float.PositiveInfinity, ping.dMin);

            for (int i = 0; i < ping.rayCount; i++)
            {
                Assert.IsFalse(ArcMath.HasReflection(ping, i), "a missed ray is no information, not a far surface");
            }
        }

        [Test]
        public void LoudnessDrivesReachAndDensity()
        {
            Assert.AreEqual(profile.minRadius, ArcMath.PingRadius(0f, profile), 1e-4f);
            Assert.AreEqual(profile.maxRadius, ArcMath.PingRadius(1f, profile), 1e-4f);
            Assert.Greater(ArcMath.PingRadius(0.9f, profile), ArcMath.PingRadius(0.2f, profile));

            Assert.AreEqual(profile.minRays | 1, ArcMath.RayCount(0f, profile));
            Assert.AreEqual(profile.maxRays | 1, ArcMath.RayCount(1f, profile));
            Assert.LessOrEqual(ArcMath.RayCount(1f, profile), profile.CapacityRays,
                "a ping may never ask for more rays than the pooled buffers hold");

            for (int step = 0; step <= 10; step++)
            {
                Assert.AreEqual(1, ArcMath.RayCount(step / 10f, profile) % 2,
                    "an even ray count puts the aim direction exactly between two samples");
            }
        }

        [Test]
        public void AlphaStartsBrightAndEndsInvisible()
        {
            float life = 1.25f;
            Assert.Greater(ArcMath.Alpha(0f, life, profile.alphaCurve), 0.9f);
            Assert.AreEqual(0f, ArcMath.Alpha(life, life, profile.alphaCurve), 1e-4f);
            Assert.AreEqual(0f, ArcMath.Alpha(life * 3f, life, profile.alphaCurve), 1e-4f);
        }

        [Test]
        public void SampleAnglesSpanTheCone()
        {
            // An odd ray count is what puts one ray exactly on the aim direction, so the centre of
            // the cone is never between two samples.
            PingRecord ping = MakePing(profile, 1f, 1f, 1f, 1f, 1f);
            float half = profile.ConeHalfRad;

            Assert.AreEqual(-half, ArcMath.SampleAngle(ping, 0) - ping.aimAngleRad, 1e-5f);
            Assert.AreEqual(half, ArcMath.SampleAngle(ping, ping.rayCount - 1) - ping.aimAngleRad, 1e-5f);
            Assert.AreEqual(0f, ArcMath.SampleAngle(ping, 2) - ping.aimAngleRad, 1e-5f);
        }

        [Test]
        public void EmissionPulse_TravelsFromThePlayerToTheNearestSurface()
        {
            profile.emissionPulseSeconds = 0.16f;

            // The cue is the outbound half of the sound: it has to leave the player and stop on the nearest
            // surface the fan measured. A cue that runs past that surface points at nothing.
            foreach (float nearest in new[] { 0.6f, 2f, 6f })
            {
                Assert.AreEqual(0f, ArcMath.EmissionRadius(0f, profile.waveSpeed, nearest), 1e-5f,
                    "the cue starts at the player");
                Assert.LessOrEqual(ArcMath.EmissionRadius(0.05f, profile.waveSpeed, nearest), nearest + 1e-5f);
                Assert.AreEqual(nearest, ArcMath.EmissionRadius(5f, profile.waveSpeed, nearest), 1e-5f,
                    "once it has reached the surface it stays on it instead of running into the dark");
            }

            Assert.IsFalse(ArcMath.HasEmissionPulse(profile.emissionPulseSeconds * 2f, profile));
            Assert.AreEqual(0f, ArcMath.EmissionAlpha(profile.emissionPulseSeconds, profile), 1e-5f);

            profile.emissionPulseSeconds = 0f;
            Assert.IsFalse(ArcMath.HasEmissionPulse(0.01f, profile), "zero seconds disables the cue entirely");
            Assert.AreEqual(0f, ArcMath.EmissionAlpha(0.01f, profile), 1e-6f);
        }



        [Test]
        public void PingRecordReuseResetsTrackedExtremes()
        {
            PingRecord ping = MakePing(profile, 2f, 8f);
            Assert.AreEqual(2f, ping.dMin, 1e-5f);
            Assert.AreEqual(8f, ping.dMax, 1e-5f);

            ping.Begin(ping.origin, 0.5f, 0f, profile.ConeHalfRad, 4f, 1f, 1, 99);
            ping.WriteSample(0, 3f, 1f, SurfaceKind.Plain, true);

            Assert.AreEqual(3f, ping.dMin, 1e-5f, "a pooled record must not inherit the previous ping's dMin");
            Assert.AreEqual(3f, ping.dMax, 1e-5f);
            Assert.AreEqual(1, ping.ValidSampleCount);
        }
    }
}
