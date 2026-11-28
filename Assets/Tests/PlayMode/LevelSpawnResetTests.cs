using System.Collections;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoMaze.Tests.PlayMode
{
    /// <summary>
    /// The spawn is where a death before the first sanctuary returns the body.
    ///
    /// <see cref="MazeLevel"/> places the player from its own Awake, which runs before the player's; a
    /// placement that moved only the transform left the rigidbody at the scene's authored position, and
    /// <see cref="Player.Position"/> — which reads the body — reported the world origin. In the corridor the
    /// origin is a wall cell, so the retry put the body inside the rock. These two cases pin the halves of
    /// that: the placement must reach the body before Awake, and the session must keep the spawn the level
    /// told it.
    /// </summary>
    public class LevelSpawnResetTests : BlockoutRig
    {
        static readonly Vector2 Spawn = new Vector2(6f, 8f);

        [UnityTest]
        public IEnumerator PlacingTheBody_BeforeItsOwnAwake_MovesTheBodyNotJustTheTransform()
        {
            GameObject host = New("rig unawakened player", false);
            host.transform.position = Vector2.zero;
            host.AddComponent<Rigidbody2D>().gravityScale = 0f;

            var unpreplaced = host.AddComponent<Player>();
            Wire(unpreplaced, "director", director);
            Wire(unpreplaced, "marks", marks);

            // The level's order: place, then activate. Awake has not run yet at the placement.
            unpreplaced.PlaceAt(Spawn);
            host.SetActive(true);
            yield return null;

            Assert.Less(Vector2.Distance(unpreplaced.Position, Spawn), 0.01f,
                        "the body is at " + unpreplaced.Position + ", not at the placement " + Spawn);
        }

        [Test]
        public void TheSession_KeepsTheSpawnTheLevelToldIt()
        {
            player.PlaceAt(Vector2.zero);

            GameObject host = New("rig spawn session", false);
            var session = host.AddComponent<LevelSession>();
            Wire(session, "player", player);
            Wire(session, "director", director);
            host.SetActive(true);

            player.PlaceAt(Spawn);
            session.SetSpawn(Spawn);

            Assert.Less(Vector2.Distance(session.Checkpoint, Spawn), 0.01f,
                        "the checkpoint is " + session.Checkpoint + ", not the spawn " + Spawn);
        }
    }
}
