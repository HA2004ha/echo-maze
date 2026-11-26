using System.Collections;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoMaze.Tests.PlayMode
{
    /// <summary>
    /// Listen mode is a view, not a wave: it emits ripples for a moving enemy and a landmark, and a
    /// noise zone masks it completely.
    /// </summary>
    public class ListenFieldTests : BlockoutRig
    {
        [UnityTest]
        public IEnumerator Listening_EmitsARippleForAMovingEnemyAndALandmark()
        {
            Crawler crawler = NewCrawler(new Vector2(0f, 2f));
            var landmarkObject = New("rig landmark");
            landmarkObject.transform.position = new Vector2(1f, 0f);
            landmarkObject.AddComponent<SoundLandmark>().Build(Color.grey, 1f, "test");

            player.SetListening(true);
            player.enabled = false;

            var fieldObject = New("listen field");
            var field = fieldObject.AddComponent<ListenField>();
            field.Build(player, director);

            yield return null;
            yield return null;

            Assert.Greater(field.LastPulseCount, 0, "Listen mode drew nothing for a moving enemy and a landmark");
            Assert.IsFalse(field.IsMasked);
        }

        [UnityTest]
        public IEnumerator ANoiseZone_MasksListenMode()
        {
            Crawler crawler = NewCrawler(new Vector2(0f, 2f));
            player.SetListening(true);
            player.enabled = false;

            var fieldObject = New("listen field");
            var field = fieldObject.AddComponent<ListenField>();
            field.Build(player, director);

            yield return null;

            var zoneObject = New("rig noise zone");
            var zone = zoneObject.AddComponent<NoiseZone>();
            zone.Build(player.Position, new Vector2(4f, 4f));

            yield return null;
            yield return null;

            Assert.IsTrue(field.IsMasked, "the noise zone did not mask Listen mode");
            Assert.AreEqual(0, field.LastPulseCount, "a masked Listen mode still drew ripples");
            Assert.IsNotNull(crawler);
        }
    }
}
