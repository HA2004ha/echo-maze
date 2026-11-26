using System.Collections;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoMaze.Tests.PlayMode
{
    /// <summary>
    /// The pause page stops the run, not only the physics. These cases pin the two defects the pause pass
    /// fixed: the unscaled clock kept counting while the panel was up, and the body kept reading gameplay
    /// input with the clock stopped.
    /// </summary>
    public class PauseSessionTests : BlockoutRig
    {
        [UnityTest]
        public IEnumerator PausedSession_DoesNotAddTimeToTheRun()
        {
            player.PlaceAt(Vector2.zero);
            GameObject host = New("pause session", false);
            var session = host.AddComponent<LevelSession>();
            Wire(session, "player", player);
            Wire(session, "director", director);
            host.SetActive(true);

            session.SetPaused(true);
            float before = session.ElapsedSeconds;
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.AreEqual(before, session.ElapsedSeconds, 0.001f,
                            "the run clock kept counting while the game was paused");
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            session.SetPaused(false);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator PausedPlayer_DoesNotKeepAimingOrInteracting()
        {
            GameObject host = New("pause session", false);
            var session = host.AddComponent<LevelSession>();
            Wire(session, "player", player);
            Wire(session, "director", director);
            host.SetActive(true);

            session.SetPaused(true);
            Time.timeScale = 0f;
            yield return null;
            Assert.IsNull(player.Nearby,
                          "the player still reported an interactable while paused");
            session.SetPaused(false);
            Time.timeScale = 1f;
        }
    }
}
