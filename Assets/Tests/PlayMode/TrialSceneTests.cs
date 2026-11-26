using System.Collections;
using EchoMaze.Gameplay;
using EchoMaze.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EchoMaze.Tests.PlayMode
{
    /// <summary>
    /// The trial scenes are generated files; these cases load each one and let the components build their
    /// runtime pieces (room zones, holdout ring, resonance plates). A missing reference or a constructor
    /// call to a Unity API is an error in Play Mode, so this is the test that catches a scene that looks
    /// right as YAML and throws on the first frame.
    /// </summary>
    public class TrialSceneTests
    {
        /// <summary>
        /// The fixtures share one process. Leaving a trial scene loaded would leave its LevelSession in the
        /// next fixture's search, which is exactly the isolation the victory fixture asserts.
        /// </summary>
        [UnityTearDown]
        public IEnumerator ReturnToTheSandbox()
        {
            SceneManager.LoadScene("Sandbox", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryTrialScene_LoadsWithALevelAndASession()
        {
            foreach (ChapterStory trial in TrialCatalog.All)
            {
                SceneManager.LoadScene(trial.Scene, LoadSceneMode.Single);
                yield return null;
                yield return null;

                Assert.IsNotNull(Object.FindAnyObjectByType<MazeLevel>(), trial.Scene + " has no MazeLevel");
                Assert.IsNotNull(Object.FindAnyObjectByType<LevelSession>(), trial.Scene + " has no LevelSession");
                Assert.IsNotNull(Object.FindAnyObjectByType<Player>(), trial.Scene + " has no Player");
            }
        }

        [UnityTest]
        public IEnumerator TheRoomsTrial_BuildsRoomZonesAndAValve()
        {
            SceneManager.LoadScene(TrialCatalog.At(0).Scene, LoadSceneMode.Single);
            yield return null;
            yield return null;

            Assert.GreaterOrEqual(Object.FindObjectsByType<RoomZone>(FindObjectsSortMode.None).Length, 3,
                                  "the quarters did not build its chamber zones");
            Assert.IsNotNull(Object.FindAnyObjectByType<Valve>(), "the quarters did not build its valve");
        }

        [UnityTest]
        public IEnumerator TheHoldoutTrial_BuildsItsObjective()
        {
            SceneManager.LoadScene(TrialCatalog.At(1).Scene, LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<HoldoutObjective>(),
                             "the vigil did not build its holdout objective");
        }

        [UnityTest]
        public IEnumerator TheBellRoom_BuildsItsPlatesAndObjective()
        {
            SceneManager.LoadScene(TrialCatalog.At(2).Scene, LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.AreEqual(3, Object.FindObjectsByType<ResonancePlate>(FindObjectsSortMode.None).Length,
                            "the bell room did not build three plates");
            Assert.IsNotNull(Object.FindAnyObjectByType<ResonanceObjective>(),
                             "the bell room did not build its objective");
        }
    }
}
