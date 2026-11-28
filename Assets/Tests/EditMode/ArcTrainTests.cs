using System.Collections.Generic;
using EchoMaze.Core;
using EchoMaze.Data;
using NUnit.Framework;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// The train itself: three arcs staggered in time, deforming less as they come in, sharing one
    /// fracture mask, and a 360 degree pulse that has to close. These are the behaviours that make a
    /// ping read as a wave travelling at you instead of a ring blinking once.
    /// </summary>
    public class ArcTrainTests
    {
        EchoTuningProfile profile;
        readonly List<Object> spawned = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            profile = ScriptableObject.CreateInstance<EchoTuningProfile>();
            profile.arcsPerPing = 3;
            profile.arcInterval = 0.12f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object body in spawned)
            {
                Object.DestroyImmediate(body);
            }

            spawned.Clear();
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void Arcs_AreBornOneIntervalApart()
        {
            Assert.That(ArcMath.ArcAge(0.5f, 0, profile.arcInterval), Is.EqualTo(0.5f));
            Assert.That(ArcMath.ArcAge(0.5f, 1, profile.arcInterval), Is.EqualTo(0.38f));
            Assert.That(ArcMath.ArcAge(0.05f, 1, profile.arcInterval), Is.LessThan(0f),
                "the second arc has not left the player yet at 0.05s");
        }

        [Test]
        public void Train_OutlivesItsFirstArc()
        {
            float single = ArcMath.ArcLife(6.5f, profile.waveSpeed, profile.rKill);
            float train = ArcMath.TrainLife(6.5f, profile.waveSpeed, profile.rKill,
                                            profile.arcsPerPing, profile.arcInterval);

            Assert.Greater(train, single,
                "if the ping is retired with the outer arc, the inner arcs are cut off mid-flight");
            Assert.That(train, Is.EqualTo(single + 2f * profile.arcInterval).Within(1e-4f));
        }

        [Test]
        public void OlderArcsAreFurtherHomeThanYoungerOnes()
        {
            // The train is the same measurement at three points of its trip: arc 0 has travelled longest,
            // so it is the innermost, and the newest arc is the outer edge of the field.
            float life = ArcMath.ArcLife(6f, profile.waveSpeed, profile.rKill);
            float age = 0.4f;

            float oldest = ArcMath.Collapse(ArcMath.ArcAge(age, 0, profile.arcInterval), life);
            float middle = ArcMath.Collapse(ArcMath.ArcAge(age, 1, profile.arcInterval), life);
            float newest = ArcMath.Collapse(ArcMath.ArcAge(age, 2, profile.arcInterval), life);

            Assert.Greater(oldest, middle);
            Assert.Greater(middle, newest);

            float shell = 3f;
            Assert.Less(ArcMath.SampleRadius(shell, oldest, profile.rKill),
                        ArcMath.SampleRadius(shell, newest, profile.rKill));
        }

        [Test]
        public void EveryArcOfOnePing_ShowsTheSameGaps()
        {
            PingRecord ping = FlatProfile(121, 3f);
            SurfaceRead.Compute(ping, profile);
            EchoRenderer renderer = Renderer();

            int outer = DrawnQuads(renderer, ping, 0, 0f);
            int middle = DrawnQuads(renderer, ping, 1, 0.25f);
            int inner = DrawnQuads(renderer, ping, 2, 0.5f);

            Assert.Greater(outer, 0, "the arc drew nothing");
            Assert.AreEqual(outer, middle, "the gaps crawled between arcs: the eye cannot track the wave");
            Assert.AreEqual(outer, inner);
        }

        [Test]
        public void Fracture_ActuallyRemovesSegments()
        {
            profile.flatDropChance = 0.3f;
            PingRecord ping = FlatProfile(121, 3f);
            SurfaceRead.Compute(ping, profile);

            int drawn = DrawnQuads(Renderer(), ping, 0, 0f);
            Assert.Less(drawn, ping.rayCount - 1,
                "a flat wall with a drop chance set must come back broken, not as a full ring");
        }

        [Test]
        public void ClosedRing_BridgesItsOwnSeam()
        {
            profile.flatDropChance = 0f;
            PingRecord ping = FlatProfile(121, 1.5f, closedRing: true);
            SurfaceRead.Compute(ping, profile);

            int quads = DrawnQuads(Renderer(), ping, 0, 0f);
            Assert.AreEqual(ping.rayCount, quads,
                "a 360 degree pulse that does not close shows a seam the player reads as an opening");
        }

        [Test]
        public void OpenCone_EndsAtItsEdges()
        {
            profile.flatDropChance = 0f;
            PingRecord ping = FlatProfile(121, 3f);
            SurfaceRead.Compute(ping, profile);

            int quads = DrawnQuads(Renderer(), ping, 0, 0f);
            Assert.AreEqual(ping.rayCount - 1, quads,
                "a cone must not wrap: the gap at the aim line is what says this is ahead of you, not around you");
        }

        /// <summary>
        /// The bug this locks: a wave that ended shrank the mesh's vertex buffer, and the next wave's grow-back
        /// never drew — the first ping of a session was visible, every ping after it was blank. The buffer and
        /// the sub-mesh now only grow, and the index count is what ends a wave.
        /// </summary>
        [Test]
        public void ASecondWaveAfterAnEmptyFrame_StillDraws()
        {
            profile.flatDropChance = 0f;
            PingRecord ping = FlatProfile(121, 3f);
            SurfaceRead.Compute(ping, profile);
            EchoRenderer renderer = Renderer();

            int first = DrawnQuads(renderer, ping, 0, 0f);
            Assert.Greater(first, 0, "the first wave drew nothing, so the rest of this test proves nothing");

            // The wave ends: one frame with no quads at all, then the next ping.
            renderer.BeginFrame();
            renderer.EndFrame();

            int second = DrawnQuads(renderer, ping, 0, 0f);
            Assert.AreEqual(first, second, "the second wave drew a different number of quads");

            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(second * 6, (int)mesh.GetIndexCount(0),
                "the sub-mesh has to cover the quads of this frame, not the vertex count of the buffer");
            Assert.AreEqual(0, (int)mesh.GetIndexCount(0) % 3,
                "a triangle list with a length that is not a multiple of three is rejected by Unity");
        }

        int DrawnQuads(EchoRenderer renderer, PingRecord ping, int arcIndex, float collapse)
        {
            renderer.BeginFrame();
            renderer.AddArc(ping, arcIndex, collapse, 1f, 0f, profile);
            renderer.EndFrame();
            return renderer.LastQuadCount;
        }

        EchoRenderer Renderer()
        {
            var body = new GameObject("test field");
            spawned.Add(body);
            return body.AddComponent<EchoRenderer>();
        }

        /// <summary>
        /// A synthetic all-hit profile at a constant distance: locally flat by construction, so the only
        /// thing left to prove is how the arc is cut up and connected, with no physics in the way.
        /// </summary>
        static PingRecord FlatProfile(int rays, float distance, bool closedRing = false)
        {
            var ping = new PingRecord();
            ping.Begin(Vector2.zero, 0.7f, 0f, closedRing ? Mathf.PI : 32f * Mathf.Deg2Rad,
                       distance, 0f, rays, 1234, closedRing);

            for (int i = 0; i < rays; i++)
            {
                ping.WriteSample(i, distance, 1f, SurfaceKind.Plain, true);
            }

            return ping;
        }
    }
}
