using System.Collections.Generic;
using System.IO;
using EchoMaze.Gameplay;
using EchoMaze.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// The three trials are files too. These tests hold them to the same reachability rules as the story
    /// chapters, and add the questions the new archetypes ask: a room letter must own floor, a holdout must
    /// have a ring and a locked exit, and a resonance room must have plates.
    /// </summary>
    public class TrialLevelTests
    {
        static ChapterStory[] All => TrialCatalog.All;

        static MazeGrid Load(ChapterStory chapter)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(chapter.GridPath);
            Assert.IsNotNull(asset, chapter.GridPath + " is missing or not imported");
            return MazeGrid.Parse(asset.text, chapter.CellSize);
        }

        static Vector2Int Spawn(MazeGrid grid)
        {
            Assert.IsTrue(grid.FindFirst(MazeGrid.Spawn, out Vector2Int spawn), "missing P");
            return spawn;
        }

        static Vector2Int Exit(MazeGrid grid)
        {
            Assert.IsTrue(grid.FindFirst(MazeGrid.Exit, out Vector2Int exit), "missing E");
            return exit;
        }

        [Test]
        public void ThereAreAtLeastThreeTrials_WithOneOfEachArchetype()
        {
            Assert.GreaterOrEqual(TrialCatalog.Count, 3, "the trials page promises three rooms");
            var seen = new HashSet<LevelArchetype>();
            foreach (ChapterStory trial in All)
            {
                Assert.IsTrue(trial.IsTrial, trial.Scene + " is in the trial catalogue but not marked as a trial");
                Assert.IsTrue(seen.Add(trial.Archetype), trial.Scene + " repeats an archetype");
            }

            CollectionAssert.AreEquivalent(
                new[] { LevelArchetype.Rooms, LevelArchetype.Holdout, LevelArchetype.Resonance }, seen);
        }

        [Test]
        public void EveryTrial_CanBeWalkedFromSpawnToExit_WithItsDoorsOpen()
        {
            foreach (ChapterStory trial in All)
            {
                MazeGrid grid = Load(trial);
                CollectionAssert.Contains(grid.Reachable(Spawn(grid), true), Exit(grid),
                                          trial.Scene + " has an exit that cannot be reached even with its doors open");
            }
        }

        [Test]
        public void EveryTrial_GatesItsExitBehindALockedDoor()
        {
            foreach (ChapterStory trial in All)
            {
                MazeGrid grid = Load(trial);
                Assert.Greater(grid.FindAll(MazeGrid.LockedDoor).Count, 0,
                               trial.Scene + " needs an L: a trial's exit is opened by the room, not walked to");
                CollectionAssert.DoesNotContain(grid.Reachable(Spawn(grid), false), Exit(grid),
                                                trial.Scene + " can be finished without solving the room");
            }
        }

        [Test]
        public void EveryTrialMarker_IsOnFloorThePlayerCanReach()
        {
            foreach (ChapterStory trial in All)
            {
                MazeGrid grid = Load(trial);
                HashSet<Vector2Int> reachable = grid.Reachable(Spawn(grid), true);
                foreach (char marker in new[]
                         {
                             MazeGrid.Crawler, MazeGrid.Patrol, MazeGrid.Hollow, MazeGrid.Sanctuary,
                             MazeGrid.Glass, MazeGrid.ResonancePlate, MazeGrid.HoldoutZone, MazeGrid.Valve
                         })
                {
                    foreach (Vector2Int cell in grid.FindAll(marker))
                    {
                        Assert.IsFalse(grid.BlocksMovement(cell.x, cell.y, false),
                                       trial.Scene + ": '" + marker + "' at " + cell + " is inside something solid");
                        CollectionAssert.Contains(reachable, cell,
                                                  trial.Scene + ": '" + marker + "' at " + cell +
                                                  " is sealed away from the player");
                    }
                }
            }
        }

        [Test]
        public void TheRoomsTrial_HasRoomSeedsAndAValve()
        {
            MazeGrid grid = Load(TrialCatalog.At(0));
            int roomSeeds = 0;
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (MazeGrid.IsRoomSeed(grid.CharAt(x, y)))
                    {
                        roomSeeds++;
                    }
                }
            }

            Assert.GreaterOrEqual(roomSeeds, 3, "the rooms trial needs at least three named chambers");
            Assert.Greater(grid.FindAll(MazeGrid.Valve).Count, 0, "the rooms trial needs a valve to open its L");
        }

        [Test]
        public void TheHoldoutTrial_HasARingAndTheResonanceTrial_HasPlates()
        {
            MazeGrid holdout = Load(TrialCatalog.At(1));
            MazeGrid resonance = Load(TrialCatalog.At(2));
            Assert.Greater(holdout.FindAll(MazeGrid.HoldoutZone).Count, 0, "holdout needs Z cells");
            Assert.GreaterOrEqual(resonance.FindAll(MazeGrid.ResonancePlate).Count, 3,
                                  "the bell room needs at least three plates");
        }

        [Test]
        public void EveryTrial_HasABuiltSceneAndADocument()
        {
            string indexPath = "Docs/LEVELS/README.md";
            Assert.IsTrue(File.Exists(indexPath), "the level document index is missing");
            string index = File.ReadAllText(indexPath);

            foreach (ChapterStory trial in All)
            {
                string scene = "Assets/Scenes/" + trial.Scene + ".unity";
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(scene),
                                 scene + " does not exist: run Build Everything");
                Assert.IsTrue(File.Exists(trial.DocPath), trial.DocPath + " is missing");
                StringAssert.Contains(trial.Scene, index, trial.Scene + " is not linked from Docs/LEVELS/README.md");
            }
        }
    }
}
