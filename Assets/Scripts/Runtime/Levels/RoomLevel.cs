using System;
using System.Collections.Generic;
using EchoMaze.Core;
using EchoMaze.Data;
using EchoMaze.Gameplay;
using UnityEngine;

namespace EchoMaze.Levels
{
    /// <summary>
    /// Chapters II–X, the rooms: a <see cref="GridLevel"/> whose grid comes from a room-graph JSON.
    ///
    /// The level is authored as rooms and corridors, not as a grid of cells. <see cref="RoomRasterizer"/>
    /// turns that graph into the grid the rest of the game already reads, and <see cref="GridLevel"/> builds
    /// the same colliders, doors and zones it builds for chapter I. So "rooms instead of a hedge maze" costs
    /// one parser and one rasterizer, and buys the rooms the camera, the wave and the tests already know how
    /// to handle.
    ///
    /// The one thing this adds is the creatures. A room graph names a crawler and its patrol in rooms, and the
    /// rasterizer turns each beat into a cell; this class then places the crawler and its waypoints, and the
    /// hollows, as scene objects — the same objects <c>ChapterSceneSetup</c> places for an ASCII level. They
    /// are built here rather than by the editor because a room level only knows its cells at runtime.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-20)]
    public sealed class RoomLevel : GridLevel
    {
        [Tooltip("The room graph: rooms, corridors, content. The file is the level.")]
        [SerializeField] TextAsset levelFile;

        public RoomLevelData Data { get; private set; }

        void Awake()
        {
            if (levelFile == null)
            {
                Debug.LogError(name + " is missing its room-graph JSON: the room would be empty. Rebuild the " +
                               "scene with Tools/Echo Maze.", this);
                return;
            }

            try
            {
                Data = RoomLevelData.Parse(levelFile.text);
            }
            catch (FormatException error)
            {
                Debug.LogError(name + " does not parse: " + error.Message, this);
                return;
            }

            RoomRasterizer.Rasterized raster;
            try
            {
                raster = RoomRasterizer.Rasterize(Data);
            }
            catch (FormatException error)
            {
                Debug.LogError(name + " does not rasterize: " + error.Message, this);
                return;
            }

            foreach (string warning in raster.Warnings)
            {
                Debug.LogWarning(warning, this);
            }

            BuildAll(raster.Grid);
        }

        /// <summary>
        /// Places the creatures the graph asked for. A crawler walks its patrol rooms in order; the first beat
        /// is also its spawn, so a checkpoint reset returns it to a cell it was always going to pass through.
        /// Hollows are one object per hollow cell, sized just inside the room so a doorway is not cover.
        /// </summary>
        protected override void AfterBuild()
        {
            PlaceCrawlers();
            PlaceHollows();
        }

        void PlaceCrawlers()
        {
            if (grid == null || director == null || player == null)
            {
                return;
            }

            List<Vector2Int> patrolCells = grid.FindAll(MazeGrid.Patrol);
            var patrol = new List<Vector2>();
            foreach (Vector2Int cell in patrolCells)
            {
                patrol.Add(grid.WorldOfCell(cell.x, cell.y));
            }

            int index = 0;
            foreach (Vector2Int spawn in grid.FindAll(MazeGrid.Crawler))
            {
                // The spawn is the first beat, so the loop closes back on the cell the checkpoint reset
                // restores. Without it the creature would circle its patrol points and never revisit the
                // place it started, which looks like a different creature after every death.
                var points = new List<Vector2> { grid.WorldOfCell(spawn.x, spawn.y) };
                points.AddRange(patrol);
                if (points.Count < 2)
                {
                    // A creature with no route would stand still forever: give it the nearest open cell
                    // as a two-point beat so it is still something the player can watch and avoid.
                    points.Add(NeighbourFloor(spawn));
                }

                index++;
                PlaceCrawler(points[0], points, "Crawler " + index, index);
            }
        }

        /// <summary>The nearest non-wall cell to a spawn, for the degenerate one-waypoint fallback.</summary>
        Vector2 NeighbourFloor(Vector2Int spawn)
        {
            for (int radius = 1; radius <= 2; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        var cell = new Vector2Int(spawn.x + dx, spawn.y + dy);
                        if (cell.x > 0 && cell.y > 0 && cell.x < grid.Width - 1 && cell.y < grid.Height - 1 &&
                            !grid.IsWall(cell.x, cell.y))
                        {
                            return grid.WorldOfCell(cell.x, cell.y);
                        }
                    }
                }
            }

            return grid.WorldOfCell(spawn.x, spawn.y);
        }

        void PlaceHollows()
        {
            if (grid == null || player == null)
            {
                return;
            }

            int index = 0;
            foreach (Vector2Int cell in grid.FindAll(MazeGrid.Hollow))
            {
                index++;
                var go = new GameObject("Hollow " + index);
                go.SetActive(false);
                go.transform.SetParent(transform, false);
                go.transform.position = grid.WorldOfCell(cell.x, cell.y);

                var hollow = go.AddComponent<Hollow>();
                hollow.Build(player, session, grid.WorldOfCell(cell.x, cell.y),
                             new Vector2(cellSize * 0.9f, cellSize * 0.9f));

                go.SetActive(true);
            }
        }

        /// <summary>
        /// A crawler, built the way <c>SceneKit.EnsureCrawler</c> builds one, but at runtime: the room level
        /// is what knows the patrol, so it cannot be an editor-time object. The body, colliders and surface
        /// are set here; the brain, the noise subscription and the roar clock come from the ordinary
        /// <see cref="Crawler"/> lifecycle, so there is one crawl, not two.
        ///
        /// The object is built inactive and switched on at the end. <see cref="Crawler.Awake"/> reads the
        /// patrol and the seed, and a component added to an active object wakes before it can be configured.
        /// </summary>
        void PlaceCrawler(Vector2 spawn, List<Vector2> patrol, string objectName, int crawlSeed)
        {
            var go = new GameObject(objectName);
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            go.transform.position = spawn;
            go.layer = LayerMask.NameToLayer("Enemy");

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;

            const float bumpRadius = 0.32f;
            const float bumpSeparation = 0.42f;
            CircleCollider2D left = go.AddComponent<CircleCollider2D>();
            left.radius = bumpRadius;
            left.offset = new Vector2(-bumpSeparation, 0f);
            CircleCollider2D right = go.AddComponent<CircleCollider2D>();
            right.radius = bumpRadius;
            right.offset = new Vector2(bumpSeparation, 0f);

            var surface = go.AddComponent<EchoSurface>();
            surface.kind = SurfaceKind.Crawler;
            surface.reflectivity = 1f;

            var crawler = go.AddComponent<Crawler>();
            crawler.Build(director, player, patrol.ToArray(), crawlSeed);

            go.SetActive(true);
        }
    }
}
