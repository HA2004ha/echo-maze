using System.Collections.Generic;
using EchoMaze.Gameplay;
using EchoMaze.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// The room graph behind chapters II–X: every file parses, every corridor routes, the spawn can walk to
    /// the exit, and the graph still looks like a maze rather than a corridor with rooms hung off it.
    ///
    /// These are assertions about the JSON and about the grid the rasterizer makes from it. They are the
    /// questions a designer used to answer by walking the level in Play Mode, and they run without an engine
    /// scene, so a bad room edit is caught before a scene is ever built.
    /// </summary>
    public class RoomLevelTests
    {
        static IEnumerable<ChapterStory> RoomChapters()
        {
            foreach (ChapterStory chapter in ChapterCatalog.All)
            {
                if (chapter.HasRooms)
                {
                    yield return chapter;
                }
            }
        }

        static RoomLevelData Load(ChapterStory chapter)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(chapter.RoomPath);
            Assert.IsNotNull(asset, chapter.RoomPath + " is missing or was never imported, so " +
                                    chapter.Scene + " would build as an empty room");
            return RoomLevelData.Parse(asset.text);
        }

        static string Name(ChapterStory chapter) => chapter.Scene + " (" + chapter.RoomPath + ")";

        [Test]
        public void ChapterOne_StaysAMaze_AndChaptersTwoToTenAreRooms()
        {
            Assert.IsFalse(ChapterCatalog.At(0).HasRooms,
                           "chapter I is the hedge maze and must stay a text grid");
            Assert.IsFalse(string.IsNullOrEmpty(ChapterCatalog.At(0).GridPath),
                           "chapter I lost its maze file");

            int roomChapters = 0;
            for (int i = 1; i < ChapterCatalog.Count; i++)
            {
                ChapterStory chapter = ChapterCatalog.At(i);
                roomChapters++;
                Assert.IsTrue(chapter.HasRooms, chapter.Scene + " is not a room-graph chapter");
                StringAssert.EndsWith(".json", chapter.RoomPath, chapter.Scene + " does not point at JSON");
                Assert.AreEqual(LevelArchetype.Rooms, chapter.Archetype,
                                chapter.Scene + " is a room graph but is still catalogued as a maze");
            }

            Assert.GreaterOrEqual(roomChapters, 9, "the story should have nine room chapters");
        }

        [Test]
        public void EveryRoomChapter_ParsesValidatesAndRasterizesWithoutWarnings()
        {
            foreach (ChapterStory chapter in RoomChapters())
            {
                RoomLevelData data = Load(chapter);
                data.Validate();

                RoomRasterizer.Rasterized raster = RoomRasterizer.Rasterize(data);
                CollectionAssert.IsEmpty(raster.Warnings, Name(chapter) + " rasterized with warnings");
                Assert.IsNotNull(raster.Grid, Name(chapter) + " produced no grid");
                Assert.Greater(raster.Grid.Width, 8, Name(chapter) + " is too narrow to walk");
                Assert.Greater(raster.Grid.Height, 8, Name(chapter) + " is too short to walk");
            }
        }

        [Test]
        public void EveryRoomChapter_IsOneConnectedGraph()
        {
            foreach (ChapterStory chapter in RoomChapters())
            {
                RoomLevelData data = Load(chapter);
                HashSet<string> reached = data.ReachableFrom(data.start);
                Assert.AreEqual(data.rooms.Length, reached.Count,
                                Name(chapter) + " has rooms the start cannot reach: " +
                                string.Join(", ", Unreached(data, reached)));
            }
        }

        [Test]
        public void EveryRoomChapter_WalksFromSpawnToExit_AndTheExitIsGated()
        {
            foreach (ChapterStory chapter in RoomChapters())
            {
                MazeGrid grid = RoomRasterizer.Rasterize(Load(chapter)).Grid;

                Assert.IsTrue(grid.FindFirst(MazeGrid.Spawn, out Vector2Int spawn),
                              Name(chapter) + " has no spawn");
                Assert.IsTrue(grid.FindFirst(MazeGrid.Exit, out Vector2Int exit),
                              Name(chapter) + " has no exit");

                HashSet<Vector2Int> open = grid.Reachable(spawn, doorsOpen: true);
                CollectionAssert.Contains(open, exit,
                                          Name(chapter) + " has an exit nobody can walk to");

                int doors = grid.FindAll(MazeGrid.Door).Count + grid.FindAll(MazeGrid.LockedDoor).Count;
                if (doors > 0)
                {
                    CollectionAssert.DoesNotContain(grid.Reachable(spawn, doorsOpen: false), exit,
                                                    Name(chapter) + " can be finished without opening a door, " +
                                                    "so the door teaches nothing");
                }
            }
        }

        [Test]
        public void EveryRoomChapter_StillFeelsLikeAMaze()
        {
            foreach (ChapterStory chapter in RoomChapters())
            {
                RoomLevelData data = Load(chapter);
                Dictionary<string, List<string>> adjacency = data.Adjacency();

                float branch = data.BranchFactor();
                Assert.GreaterOrEqual(branch, 1.5f,
                                      Name(chapter) + " branches " + branch.ToString("0.00") +
                                      " ways per room: that is a corridor, not a maze");
                Assert.LessOrEqual(branch, 2.6f,
                                   Name(chapter) + " branches " + branch.ToString("0.00") +
                                   " ways per room: too open to get lost in");

                int deadEnds = 0;
                foreach (KeyValuePair<string, List<string>> room in adjacency)
                {
                    if (room.Value.Count == 1)
                    {
                        deadEnds++;
                    }
                }

                Assert.GreaterOrEqual(deadEnds, 1, Name(chapter) + " has no dead end to explore");
                Assert.GreaterOrEqual(data.SolutionRooms(), 3,
                                      Name(chapter) + " reaches its goal in fewer than three rooms");

                int loops = data.corridors.Length - (data.rooms.Length - 1);
                Assert.GreaterOrEqual(loops, 0, Name(chapter) + " is not a connected graph");
                Assert.LessOrEqual(loops, 2, Name(chapter) + " has " + loops + " loops; the plan allows two");
            }
        }

        [Test]
        public void EveryDoorInARoomChapter_HasAStraightPassageToStandIn()
        {
            // GridLevel.BuildDoors refuses a door that is not in a straight one-cell passage. Proving it here
            // means a level fails in the test runner, not halfway through building a scene.
            foreach (ChapterStory chapter in RoomChapters())
            {
                MazeGrid grid = RoomRasterizer.Rasterize(Load(chapter)).Grid;
                var doors = new List<Vector2Int>();
                doors.AddRange(grid.FindAll(MazeGrid.Door));
                doors.AddRange(grid.FindAll(MazeGrid.LockedDoor));

                foreach (Vector2Int cell in doors)
                {
                    bool horizontal = !grid.BlocksMovement(cell.x - 1, cell.y, false) &&
                                      !grid.BlocksMovement(cell.x + 1, cell.y, false) &&
                                      grid.BlocksMovement(cell.x, cell.y - 1, true) &&
                                      grid.BlocksMovement(cell.x, cell.y + 1, true);
                    bool vertical = !grid.BlocksMovement(cell.x, cell.y - 1, false) &&
                                    !grid.BlocksMovement(cell.x, cell.y + 1, false) &&
                                    grid.BlocksMovement(cell.x - 1, cell.y, true) &&
                                    grid.BlocksMovement(cell.x + 1, cell.y, true);

                    Assert.IsTrue(horizontal || vertical,
                                  Name(chapter) + ": door at " + cell.x + "," + cell.y +
                                  " has no straight one-cell passage; BuildDoors would stop the build");
                }
            }
        }

        [Test]
        public void EveryRoomChapter_PlacesItsContentInRoomsThatExist()
        {
            foreach (ChapterStory chapter in RoomChapters())
            {
                RoomLevelData data = Load(chapter);

                foreach (ContentData item in data.content)
                {
                    Assert.IsNotNull(item, Name(chapter) + " has a null content entry");
                    Assert.IsNotNull(data.FindRoom(item.room),
                                     Name(chapter) + ": content '" + item.kind + "' names missing room '" +
                                     item.room + "'");

                    if (item.kind != "crawler")
                    {
                        continue;
                    }

                    string[] patrol = item.patrol != null && item.patrol.Length > 0
                        ? item.patrol
                        : new[] { item.room };
                    Assert.GreaterOrEqual(patrol.Length, 2,
                                          Name(chapter) + ": the crawler has one beat, so it never moves");
                    foreach (string room in patrol)
                    {
                        Assert.IsNotNull(data.FindRoom(room),
                                         Name(chapter) + ": crawler patrol names missing room '" + room + "'");
                        // The Crawler has no pathfinding: a beat in a second room would make it walk
                        // through a wall or a doorway, so the whole beat list must stay inside one room.
                        Assert.AreEqual(item.room, room,
                                        Name(chapter) + ": crawler patrol leaves its room '" + item.room +
                                        "' for '" + room + "'; it would walk through a wall");
                    }
                }
            }
        }

        [Test]
        public void EveryRoomChapter_UsesAReadableCellSizeAndASceneThatWillBeBuilt()
        {
            foreach (ChapterStory chapter in RoomChapters())
            {
                RoomLevelData data = Load(chapter);
                Assert.GreaterOrEqual(data.cellSize, 1f,
                                      Name(chapter) + " uses cells smaller than the engine assumes");
                Assert.AreEqual(chapter.CellSize, data.cellSize, 0.001f,
                                Name(chapter) + " disagrees with its catalogue cell size");
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(
                                     "Assets/Scenes/" + chapter.Scene + ".unity"),
                                 chapter.Scene + ".unity does not exist yet: run Tools/Echo Maze/Build Everything");
            }
        }

        static IEnumerable<string> Unreached(RoomLevelData data, HashSet<string> reached)
        {
            foreach (RoomRectData room in data.rooms)
            {
                if (!reached.Contains(room.id))
                {
                    yield return room.id;
                }
            }
        }
    }
}
