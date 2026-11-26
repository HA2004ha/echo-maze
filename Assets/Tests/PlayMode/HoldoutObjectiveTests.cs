using System.Collections;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoMaze.Tests.PlayMode
{
    /// <summary>The holdout clock, on a real frame clock and a real body in the ring.</summary>
    public class HoldoutObjectiveTests : BlockoutRig
    {
        [UnityTest]
        public IEnumerator StandingInTheRing_CompletesTheClock()
        {
            player.PlaceAt(Vector2.zero);
            GameObject host = New("holdout session", false);
            var session = host.AddComponent<LevelSession>();
            Wire(session, "player", player);
            Wire(session, "director", director);
            host.SetActive(true);

            var go = New("holdout objective");
            var objective = go.AddComponent<HoldoutObjective>();
            objective.Build(player, session, new Bounds(Vector2.zero, new Vector3(4f, 4f, 1f)), 0.25f,
                            new Door[0]);

            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(objective.IsComplete, "standing in the ring did not complete the holdout");
        }

        [UnityTest]
        public IEnumerator LeavingTheRing_PausesTheClock()
        {
            player.PlaceAt(Vector2.zero);
            GameObject host = New("holdout session", false);
            var session = host.AddComponent<LevelSession>();
            Wire(session, "player", player);
            Wire(session, "director", director);
            host.SetActive(true);

            var go = New("holdout objective");
            var objective = go.AddComponent<HoldoutObjective>();
            objective.Build(player, session, new Bounds(Vector2.zero, new Vector3(4f, 4f, 1f)), 0.5f,
                            new Door[0]);

            player.PlaceAt(new Vector2(20f, 20f));
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(objective.IsComplete, "the clock ran while the body was outside the ring");
        }
    }
}
