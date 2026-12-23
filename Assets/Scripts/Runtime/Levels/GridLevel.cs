using System.Collections.Generic;
using EchoMaze.Core;
using EchoMaze.Data;
using EchoMaze.Gameplay;
using UnityEngine;

namespace EchoMaze.Levels
{
    /// <summary>
    /// The room drawn from a <see cref="MazeGrid"/>: every collider, zone and interactable in the level,
    /// created from the characters in the grid. This is the part of level building that is the same whether
    /// the grid came from a text file (chapter I, the maze) or from a room-graph JSON
    /// (<see cref="RoomLevel"/>, chapters II–X). The only thing a subclass owns is where the grid comes from.
    ///
    /// Nothing here is drawn: the walls are colliders with a <see cref="SurfaceKind.Plain"/> signature, and
    /// the only picture the game makes of them is the wave that comes back.
    ///
    /// Keeping this in one class is deliberate. A second, room-shaped builder would have to re-derive the
    /// door-flush geometry, the merged-wall rule and the spawn hand-off, and the two would drift until a
    /// door only closed properly in one chapter. The room-graph path is a new <em>front end</em>; the room
    /// it builds is the same room.
    ///
    /// Deliberately no <see cref="DisallowMultipleComponent"/>: Unity applies that attribute to the whole
    /// declared type, and on this base it would forbid a <see cref="MazeLevel"/> and a <see cref="RoomLevel"/>
    /// from ever sharing the one "Maze Level" object — which is exactly what the editor has to remove and
    /// replace when a chapter changes source. The concrete subclasses carry the attribute instead.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public abstract class GridLevel : MonoBehaviour
    {
        // Draw order. Everything the level generates sits under the body (0) and its feet (-1); the
        // remembered walls and arcs are on the Echo layer above it. Floors are lowest, then masonry.
        const int FloorSortingOrder = -40;
        const int SanctuarySortingOrder = -38;
        const int WallSortingOrder = -30;
        const int ObstacleSortingOrder = -28;
        const int PropSortingOrder = -20;
        const int ExitSortingOrder = -18;

        [SerializeField] protected EchoDirector director;
        [SerializeField] protected Player player;
        [SerializeField] protected LevelSession session;
        [Tooltip("Optional: the rig whose clamp this level sets from its own extent.")]
        [SerializeField] protected PlayerCameraRig cameraRig;
        [Tooltip("Seconds a holdout room asks the player to stay in its ring. Written by the chapter builder.")]
        [SerializeField, Min(1f)] protected float holdoutSeconds = 60f;

        protected readonly List<Door> doors = new List<Door>();
        protected MazeGrid grid;
        [SerializeField] protected float cellSize = 2f;

        /// <summary>The parsed grid, for tests and for the HUD's proximity line.</summary>
        public MazeGrid Grid => grid;

        public float CellSize => cellSize;

        public int DoorCount => doors.Count;

        /// <summary>
        /// Builds the whole level from an already-parsed grid. A subclass parses its own source first and
        /// then calls this; everything after the parse is shared.
        /// </summary>
        protected void BuildAll(MazeGrid parsed)
        {
            grid = parsed;
            cellSize = parsed.CellSize;

            if (director == null || player == null)
            {
                Debug.LogError(name + " is missing its director or player: the room would be empty. " +
                               "Rebuild the scene with Tools/Echo Maze.", this);
                return;
            }

            if (!grid.FindFirst(MazeGrid.Spawn, out Vector2Int spawn))
            {
                Debug.LogError(name + " has no '" + MazeGrid.Spawn + "' cell: the player has nowhere to " +
                               "stand. Rebuild the scene with Tools/Echo Maze.", this);
                return;
            }

            BuildWalls();
            BuildObstacles();
            BuildDoors(spawn);
            BuildNoiseZones();
            BuildDeafZones();
            BuildSanctuaries();
            BuildValves();
            BuildResonance();
            BuildHoldout();
            BuildRooms();
            BuildExit();
            AfterBuild();

            Vector2 spawnWorld = grid.WorldOfCell(spawn.x, spawn.y);
            player.PlaceAt(spawnWorld);

            // The session's Awake may have run before this one and read the player at its authored
            // transform (the origin): the spawn is a fact this method owns, so it is told, not guessed.
            session?.SetSpawn(spawnWorld);

            if (cameraRig != null)
            {
                // Half the map (outer wall edge): when the player is pressed against a wall, frame that
                // wall's outer edge at the screen edge — the touch point — rather than stopping at the
                // wall's inner face and leaving the wall cut off / overlapping the body.
                cameraRig.SetBounds(new Vector2(grid.Width * cellSize * 0.5f,
                                                grid.Height * cellSize * 0.5f));
            }
        }

        void BuildWalls()
        {
            Transform root = Child("Walls");
            int index = 0;
            foreach (MazeGrid.WallRect rect in grid.WallRects())
            {
                GameObject go = new GameObject("Wall " + index++);
                go.transform.SetParent(root, false);
                go.transform.position = rect.Centre(cellSize, grid.Width, grid.Height);
                go.layer = LayerMask.NameToLayer("EchoTarget");

                var collider = go.AddComponent<BoxCollider2D>();
                collider.size = rect.Size(cellSize);

                var surface = go.AddComponent<EchoSurface>();
                surface.kind = SurfaceKind.Plain;
                surface.reflectivity = 1f;

                // The wall the wave measured, drawn as masonry. Tiled, because a merged wall rect is
                // often many cells long and one stretched stone would read as a painted stripe.
                SurfaceVisual.Attach(go, SurfaceStyle.StoneWall, director, player, rect.Size(cellSize),
                                     WallSortingOrder, tiled: true, proximity: true);
            }
        }

        /// <summary>
        /// The two objects the GDD asks a tutorial to contain: a round signature and a cornered one. They are
        /// placed as cells rather than as free transforms so that the map and the wave cannot disagree about
        /// where the pillar is.
        ///
        /// Both are deliberately smaller than their cell. They are **blockers**: the navigation grid counts
        /// their cells as impassable, the corridor beside them is too narrow to squeeze past, and the map is
        /// built so the way on goes around. The air around them is what makes them read as objects rather
        /// than wall, so it is drawn even though it cannot be walked.
        /// </summary>
        void BuildObstacles()
        {
            Transform root = Child("Obstacles");
            int index = 0;

            foreach (Vector2Int cell in grid.FindAll(MazeGrid.Pillar))
            {
                GameObject go = new GameObject("Pillar " + index++);
                go.transform.SetParent(root, false);
                go.transform.position = grid.WorldOfCell(cell.x, cell.y);
                go.layer = LayerMask.NameToLayer("EchoTarget");

                go.AddComponent<CircleCollider2D>().radius = cellSize * 0.3f;

                var surface = go.AddComponent<EchoSurface>();
                surface.kind = SurfaceKind.Plain;
                surface.reflectivity = 1f;

                // The pillar's visible disc is slightly smaller than its texture, so this size puts the
                // stone ring on the collider rather than sticking out into the corridor beside it.
                SurfaceVisual.Attach(go, SurfaceStyle.StonePillar, director, player,
                                     new Vector2(cellSize * 0.64f, cellSize * 0.64f), ObstacleSortingOrder,
                                     proximity: true);
            }

            foreach (Vector2Int cell in grid.FindAll(MazeGrid.Box))
            {
                GameObject go = new GameObject("Box " + index++);
                go.transform.SetParent(root, false);
                go.transform.position = grid.WorldOfCell(cell.x, cell.y);
                go.layer = LayerMask.NameToLayer("EchoTarget");

                // Deliberately smaller than the cell: a box that fills its cell is indistinguishable from a
                // wall, and the point of the object is the four bright corners a wall does not have.
                var collider = go.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(cellSize, cellSize) * 0.7f;

                var surface = go.AddComponent<EchoSurface>();
                surface.kind = SurfaceKind.Plain;
                surface.reflectivity = 1f;

                SurfaceVisual.Attach(go, SurfaceStyle.WoodCrate, director, player,
                                     new Vector2(cellSize * 0.7f, cellSize * 0.7f), ObstacleSortingOrder,
                                     proximity: true);
            }
        }

        /// <summary>
        /// A door cell holds a door and nothing else: the door builds its own leaf. This method only decides
        /// which mouth of the corridor the leaf stands in, and which way the player comes at it, both read
        /// from the map rather than authored — the one thing a designer should not have to remember is which
        /// way this door swings.
        ///
        /// A doorway has to be a **straight** passage: one open neighbour on each side of the same axis and
        /// walls on both flanks, so the leaf can close the corridor end flush between two wall faces. A door
        /// on a corner has no such line to stand in; the builder used to put one there anyway, which is how
        /// a leaf across one arm ended up beside a stub hanging into the other. That is a level-file mistake,
        /// so it stops the build with an error instead of shipping geometry no corridor has.
        /// </summary>
        void BuildDoors(Vector2Int spawn)
        {
            Transform root = Child("Doors");
            int index = 0;

            // Doors are closed while the map is walked, so this is the side of each door the player can
            // reach: the corridor the door is at the end of. The leaf goes in that corridor's mouth.
            HashSet<Vector2Int> spawnSide = grid.Reachable(spawn, doorsOpen: false);
            var doorCells = grid.FindAll(MazeGrid.Door);
            doorCells.AddRange(grid.FindAll(MazeGrid.LockedDoor));

            foreach (Vector2Int cell in doorCells)
            {
                bool locked = grid.CharAt(cell.x, cell.y) == MazeGrid.LockedDoor;
                bool openEastWest = !grid.IsWall(cell.x - 1, cell.y) && !grid.IsWall(cell.x + 1, cell.y);
                bool openNorthSouth = !grid.IsWall(cell.x, cell.y - 1) && !grid.IsWall(cell.x, cell.y + 1);
                bool wallFlanks = openEastWest
                    ? grid.IsWall(cell.x, cell.y - 1) && grid.IsWall(cell.x, cell.y + 1)
                    : grid.IsWall(cell.x - 1, cell.y) && grid.IsWall(cell.x + 1, cell.y);

                if (openEastWest == openNorthSouth || !wallFlanks)
                {
                    Debug.LogError("door cell " + cell.x + "," + cell.y + " is not in a straight 1-cell " +
                                   "corridor (open left/right = " + openEastWest + ", open down/up = " +
                                   openNorthSouth + ", walls on both flanks = " + wallFlanks + "): a door " +
                                   "closes the end of a corridor, so it needs exactly that. Fix the map.", this);
                    continue;
                }

                Vector2 centre = grid.WorldOfCell(cell.x, cell.y);

                GameObject go = new GameObject("Door " + index++);
                go.transform.SetParent(root, false);
                go.transform.position = centre;
                go.layer = LayerMask.NameToLayer("Trigger");

                var probe = go.AddComponent<BoxCollider2D>();
                probe.size = new Vector2(cellSize, cellSize) * 1.2f;
                probe.isTrigger = true;

                // Direction of travel from the corridor the player can reach into the door's cell. The other
                // end of the cell is the new corridor, so the leaf and the swing both face that way.
                var axis = openEastWest ? Vector2Int.right : Vector2Int.up;
                bool approachFromNegative = spawnSide.Contains(cell - axis);
                Vector2 intoCell = approachFromNegative || !spawnSide.Contains(cell + axis)
                    ? (Vector2)axis
                    : -(Vector2)axis;

                var door = go.AddComponent<Door>();
                door.Build(director, player, true, intoCell, cellSize, locked);
                doors.Add(door);

                session?.RegisterResetHook(door.ResetToStart);
            }
        }

        /// <summary>
        /// One zone per connected run of glass cells, not one per cell: three adjacent zones each with their
        /// own timer would report the same footstep three times and make the loudest floor in the game out of
        /// a patch that is meant to be a route, not an alarm.
        /// </summary>
        void BuildNoiseZones()
        {
            Transform root = Child("Noise zones");
            var taken = new HashSet<Vector2Int>();
            int index = 0;

            foreach (Vector2Int cell in grid.FindAll(MazeGrid.Glass))
            {
                if (taken.Contains(cell))
                {
                    continue;
                }

                var patch = FloodFill(cell, MazeGrid.Glass);
                foreach (Vector2Int c in patch)
                {
                    taken.Add(c);
                }

                Vector2 min = grid.WorldOfCell(cell.x, cell.y);
                Vector2 max = min;
                foreach (Vector2Int c in patch)
                {
                    Vector2 w = grid.WorldOfCell(c.x, c.y);
                    min = Vector2.Min(min, w);
                    max = Vector2.Max(max, w);
                }

                Vector2 size = max - min + new Vector2(cellSize, cellSize);
                Vector2 centre = (max + min) * 0.5f;

                GameObject go = new GameObject("Glass " + index++);
                go.transform.SetParent(root, false);
                go.transform.position = centre;

                var zone = go.AddComponent<NoisyFloor>();
                EchoTuningProfile profile = director.Profile;

                // Glass is still learned by ear first: it appears when the body stands on the patch,
                // which is the step that already told the room where the player is.
                SurfaceVisual.Attach(go, SurfaceStyle.Glass, director, player, size, FloorSortingOrder,
                                     tiled: true, proximity: true);
                zone.Build(director, player, centre, size, profile.noisyFloorStepInterval);
                zone.Noised += () => session?.Notice("the floor answers your step");
                session?.RegisterResetHook(zone.ResetRun);
            }
        }

        /// <summary>
        /// The glass cells are a floor; the close-air cells are a volume. They attenuate hearing through
        /// them and mask Listen mode while the player stands inside; the visual is deliberately nothing.
        /// </summary>
        void BuildDeafZones()
        {
            Transform root = Child("Noise zones");
            var taken = new HashSet<Vector2Int>();
            int index = 0;
            foreach (Vector2Int cell in grid.FindAll(MazeGrid.NoiseZone))
            {
                if (!taken.Add(cell))
                {
                    continue;
                }

                var patch = FloodFill(cell, MazeGrid.NoiseZone);
                foreach (Vector2Int c in patch)
                {
                    taken.Add(c);
                }

                Bounds area = BoundsOfCells(patch);
                var go = new GameObject("Noise zone " + index++);
                go.transform.SetParent(root, false);
                var zone = go.AddComponent<NoiseZone>();
                zone.Build(area.center, new Vector2(area.size.x, area.size.y));
            }
        }

        void BuildSanctuaries()
        {
            Transform root = Child("Sanctuaries");
            int index = 0;

            foreach (Vector2Int cell in grid.FindAll(MazeGrid.Sanctuary))
            {
                Vector2 centre = grid.WorldOfCell(cell.x, cell.y);

                GameObject go = new GameObject("Sanctuary " + index++);
                go.transform.SetParent(root, false);
                go.transform.position = centre;

                var zone = go.AddComponent<Sanctuary>();
                zone.Build(player, session, centre, new Vector2(cellSize, cellSize));

                // The dais has no echo collider: it is floor. It is revealed by standing on it, which is
                // also the moment its promise (a checkpoint) becomes true.
                SurfaceVisual.Attach(go, SurfaceStyle.Sanctuary, director, player,
                                     new Vector2(cellSize * 0.96f, cellSize * 0.96f), SanctuarySortingOrder,
                                     proximity: true);
                var landmark = go.AddComponent<SoundLandmark>();
                landmark.Build(new Color(0.54f, 0.63f, 0.72f, 1f), 1.1f, "sanctuary");
            }
        }

        void BuildExit()
        {
            if (!grid.FindFirst(MazeGrid.Exit, out Vector2Int cell))
            {
                Debug.LogWarning("level file has no '" + MazeGrid.Exit + "' cell: this chapter cannot be " +
                                 "finished.", this);
                return;
            }

            GameObject go = new GameObject("Exit");
            go.transform.SetParent(Child("Exit"), false);
            go.transform.position = grid.WorldOfCell(cell.x, cell.y);
            go.layer = LayerMask.NameToLayer("Trigger");

            var probe = go.AddComponent<BoxCollider2D>();
            probe.size = new Vector2(cellSize, cellSize);
            probe.isTrigger = true;

            go.AddComponent<LevelExit>().Build(session);

            // The one light the game gives away. It pulses instead of flashing, so it reads as a place
            // rather than as an echo that happens to be there.
            SurfaceVisual.Attach(go, SurfaceStyle.ExitGate, director, player,
                                 new Vector2(cellSize * 1.05f, cellSize * 1.05f), ExitSortingOrder,
                                 always: true, pulse: true);

            var landmark = go.AddComponent<SoundLandmark>();
            landmark.Build(new Color(0.54f, 0.63f, 0.72f, 1f), 1.25f, "exit");
        }

        /// <summary>
        /// A room-chain level labels each chamber with a capital letter. The letter is floor, so the body
        /// and the wave treat it as any other cell; here it is a seed for the room's bounds, and the camera
        /// uses those bounds to frame one room at a time.
        /// </summary>
        void BuildRooms()
        {
            var seeds = new List<char>();
            var seenSeeds = new HashSet<char>();
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    char c = grid.CharAt(x, y);
                    if (MazeGrid.IsRoomSeed(c) && seenSeeds.Add(c))
                    {
                        seeds.Add(c);
                    }
                }
            }

            if (seeds.Count == 0)
            {
                return;
            }

            Transform root = Child("Rooms");
            var zones = new List<RoomZone>();
            foreach (char seed in seeds)
            {
                var cells = new List<Vector2Int>();
                var visited = new HashSet<Vector2Int>();
                var queue = new Queue<Vector2Int>();

                for (int y = 0; y < grid.Height; y++)
                {
                    for (int x = 0; x < grid.Width; x++)
                    {
                        if (grid.CharAt(x, y) == seed)
                        {
                            var start = new Vector2Int(x, y);
                            if (visited.Add(start))
                            {
                                queue.Enqueue(start);
                            }
                        }
                    }
                }

                while (queue.Count > 0)
                {
                    Vector2Int cell = queue.Dequeue();
                    cells.Add(cell);
                    for (int i = 0; i < 4; i++)
                    {
                        int nx = cell.x + (i == 0 ? 1 : i == 1 ? -1 : 0);
                        int ny = cell.y + (i == 2 ? 1 : i == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= grid.Width || ny >= grid.Height)
                        {
                            continue;
                        }

                        char c = grid.CharAt(nx, ny);
                        if (c == MazeGrid.Wall || c == MazeGrid.Door || c == MazeGrid.Pillar ||
                            c == MazeGrid.Box)
                        {
                            continue;
                        }

                        // Another room's letter is a boundary even when the two rooms share open floor:
                        // a zone is a chamber, not the connected component of the whole level.
                        if (MazeGrid.IsRoomSeed(c) && c != seed)
                        {
                            continue;
                        }

                        var next = new Vector2Int(nx, ny);
                        if (visited.Add(next))
                        {
                            queue.Enqueue(next);
                        }
                    }
                }

                if (cells.Count == 0)
                {
                    continue;
                }

                var go = new GameObject("Room " + seed);
                go.transform.SetParent(root, false);
                var zone = go.AddComponent<RoomZone>();
                zone.Build(seed, BoundsOfCells(cells));
                zones.Add(zone);
            }

            if (zones.Count == 0)
            {
                return;
            }

            var directorObject = new GameObject("Room Director");
            directorObject.transform.SetParent(transform, false);
            var roomDirector = directorObject.AddComponent<RoomDirector>();
            roomDirector.Build(player, cameraRig, zones.ToArray());
        }

        /// <summary>Optional: runs after every collider and zone is built, so a subclass can place scene-only objects.</summary>
        protected virtual void AfterBuild()
        {
        }

        void BuildValves()
        {
            List<Vector2Int> cells = grid.FindAll(MazeGrid.Valve);
            if (cells.Count == 0 || player == null)
            {
                return;
            }

            session?.SetObjective("find the valve");
            Transform root = Child("Valves");
            int index = 0;
            foreach (Vector2Int cell in cells)
            {
                Vector2 centre = grid.WorldOfCell(cell.x, cell.y);
                var go = new GameObject("Valve " + index++);
                go.transform.SetParent(root, false);
                go.transform.position = centre;
                go.layer = LayerMask.NameToLayer("Trigger");

                var probe = go.AddComponent<BoxCollider2D>();
                probe.isTrigger = true;
                probe.size = new Vector2(cellSize, cellSize) * 1.1f;

                // The wheel is a small hard object in the room: the wave must be able to find it, or a
                // valve would be a thing the player can only discover by walking into it.
                var marker = new GameObject(name + " reachable marker");
                marker.transform.SetParent(go.transform, false);
                marker.layer = LayerMask.NameToLayer("EchoTarget");
                var box = marker.AddComponent<BoxCollider2D>();
                box.size = new Vector2(cellSize, cellSize) * 0.35f;
                var surface = marker.AddComponent<EchoSurface>();
                surface.kind = SurfaceKind.Plain;
                surface.reflectivity = 1f;

                // On the marker, not the valve root: the marker is the collider the wave reads, so the
                // wheel appears exactly when the wave says there is something hard there.
                SurfaceVisual.Attach(marker, SurfaceStyle.MetalWheel, director, player,
                                     new Vector2(cellSize * 0.75f, cellSize * 0.75f), PropSortingOrder,
                                     proximity: true);

                var valve = go.AddComponent<Valve>();
                valve.Build(director, player, session, doors.ToArray());
                session?.RegisterResetHook(valve.ResetRun);
            }
        }

        /// <summary>
        /// The resonance room's plates. Each one answers a different sound, so the room teaches the
        /// loudness dial without a line of text: a shout wakes the first, F wakes the second, and the
        /// third takes any echo that reaches it.
        /// </summary>
        void BuildResonance()
        {
            List<Vector2Int> cells = grid.FindAll(MazeGrid.ResonancePlate);
            if (cells.Count == 0)
            {
                return;
            }

            Transform root = Child("Plates");
            var plates = new List<ResonancePlate>();
            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int cell = cells[i];
                var go = new GameObject("Plate " + i);
                go.transform.SetParent(root, false);
                go.transform.position = grid.WorldOfCell(cell.x, cell.y);

                SurfaceVisual.Attach(go, SurfaceStyle.MetalPlate, director, player,
                                     new Vector2(cellSize * 0.9f, cellSize * 0.9f), PropSortingOrder,
                                     proximity: true);

                var plate = go.AddComponent<ResonancePlate>();
                bool fullCircle = i % 3 == 1;
                float threshold = i % 3 == 0 ? 0.55f : i % 3 == 2 ? 0.15f : 0f;
                plate.Build(director, threshold, fullCircle);
                plates.Add(plate);
            }

            var objectiveObject = new GameObject("Resonance objective");
            objectiveObject.transform.SetParent(transform, false);
            var objective = objectiveObject.AddComponent<ResonanceObjective>();
            objective.Build(plates, session, doors.ToArray());
            session?.RegisterResetHook(objective.ResetRun);
        }

        void BuildHoldout()
        {
            List<Vector2Int> cells = grid.FindAll(MazeGrid.HoldoutZone);
            if (cells.Count == 0)
            {
                return;
            }

            var go = new GameObject("Holdout objective");
            go.transform.SetParent(transform, false);
            var objective = go.AddComponent<HoldoutObjective>();
            objective.Build(player, session, BoundsOfCells(cells), holdoutSeconds, doors.ToArray());
            session?.RegisterResetHook(objective.ResetRun);
        }

        Bounds BoundsOfCells(List<Vector2Int> cells)
        {
            Vector2 min = grid.WorldOfCell(cells[0].x, cells[0].y);
            Vector2 max = min;
            foreach (Vector2Int cell in cells)
            {
                Vector2 world = grid.WorldOfCell(cell.x, cell.y);
                min = Vector2.Min(min, world);
                max = Vector2.Max(max, world);
            }

            return new Bounds((min + max) * 0.5f,
                              max - min + new Vector2(cellSize, cellSize));
        }

        List<Vector2Int> FloodFill(Vector2Int from, char marker)
        {
            var seen = new List<Vector2Int> { from };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var next = new Vector2Int(cell.x + (i == 0 ? 1 : i == 1 ? -1 : 0),
                                              cell.y + (i == 2 ? 1 : i == 3 ? -1 : 0));
                    if (grid.CharAt(next.x, next.y) == marker && !seen.Contains(next))
                    {
                        seen.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }

            return seen;
        }

        Transform Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.transform;
        }
    }
}
