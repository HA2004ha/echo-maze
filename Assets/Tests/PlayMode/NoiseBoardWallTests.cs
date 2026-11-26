using EchoMaze.Core;
using EchoMaze.Data;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EchoMaze.Tests.PlayMode
{
    /// <summary>
    /// The scene half of NoiseBoard: a wall between the noise and the listener must actually be counted
    /// as a wall. The pure arithmetic is in NoiseHearingTests; this pins that the line cast finds the
    /// surface and that the creature's own collider is not mistaken for one.
    /// </summary>
    public class NoiseBoardWallTests : BlockoutRig
    {
        [Test]
        public void AWallBetweenTheSoundAndTheListener_StopsIt()
        {
            Crawler crawler = NewCrawler(Vector2.zero);
            GameObject wall = New("test wall");
            wall.layer = LayerMask.NameToLayer("EchoTarget");
            var box = wall.AddComponent<BoxCollider2D>();
            box.size = new Vector2(4f, 0.4f);
            wall.transform.position = new Vector2(0f, 2f);
            var surface = wall.AddComponent<EchoSurface>();
            surface.kind = SurfaceKind.Plain;

            // Open air would reach 4 m at loudness 1; one wall takes the radius below 4 m.
            director.ReportNoise(new Vector2(0f, 4f), 1f);
            Assert.AreEqual(0f, crawler.Suspicion, 1e-4f,
                            "a wall between the sound and the Crawler did not attenuate it");
        }

        [Test]
        public void WithoutAWall_TheSameSoundIsHeard()
        {
            Crawler crawler = NewCrawler(Vector2.zero);
            director.ReportNoise(new Vector2(0f, 4f), 1f);
            Assert.Greater(crawler.Suspicion, 0f, "the control: the open-air sound should be heard");
        }
    }
}
