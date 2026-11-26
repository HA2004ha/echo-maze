using System.Collections;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoMaze.Tests.PlayMode
{
    /// <summary>
    /// The sanctuary's second promise: an enemy that is hunting stops at the threshold and gives up. The
    /// player can also ping inside it without being heard.
    /// </summary>
    public class SanctuaryTests : BlockoutRig
    {
        [UnityTest]
        public IEnumerator AnEnemyThatFollowsThePlayer_IntoASanctuary_GivesUp()
        {
            Crawler crawler = NewCrawler(Vector2.zero);
            director.ReportNoise(new Vector2(0f, 2f), 1f);
            Assert.IsTrue(crawler.IsHunting, "the setup did not wake the Crawler");

            var sanctuaryObject = New("rig sanctuary", false);
            var sanctuary = sanctuaryObject.AddComponent<Sanctuary>();
            sanctuary.Build(player, null, Vector2.zero, new Vector2(4f, 4f));
            sanctuaryObject.SetActive(true);
            player.PlaceAt(Vector2.zero);

            yield return null;
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsFalse(crawler.IsHunting, "the Crawler kept hunting inside the sanctuary");
        }

        [UnityTest]
        public IEnumerator APingInsideASanctuary_IsNotHeard()
        {
            Crawler crawler = NewCrawler(Vector2.zero);
            var sanctuaryObject = New("rig sanctuary", false);
            var sanctuary = sanctuaryObject.AddComponent<Sanctuary>();
            sanctuary.Build(player, null, Vector2.zero, new Vector2(4f, 4f));
            sanctuaryObject.SetActive(true);
            player.PlaceAt(Vector2.zero);

            director.ReportNoise(Vector2.zero, 1f);
            yield return null;

            Assert.IsFalse(crawler.IsHunting, "a ping inside the sanctuary was heard by the Crawler");
        }
    }
}
