using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoMaze.Levels
{
    /// <summary>
    /// Turns a room-graph into a <see cref="MazeGrid"/>.
    ///
    /// A room becomes a rectangle of its own letter; a corridor becomes a run of single floor cells joining
    /// the two facing walls, with a door cell at each gated end. The output is an ordinary grid — the same
    /// thing chapter I's text file parses into — so everything downstream is the code that already exists and
    /// is already tested: merged wall colliders, a door that closes flush in a straight one-cell passage,
    /// the room camera, the victory map.
    ///
    /// The room graph is a front end, and this class is the only place that knows how a rectangle and an edge
    /// become characters. It is pure and seeded by its input (the JSON), so an EditMode test can answer the
    /// questions that decide whether a level is playable without walking it.
    /// </summary>
    public static class RoomRasterizer
    {
        /// <summary>Smallest allowed room side, in cells. Below this a room cannot hold a door mouth and content.</summary>
        public const int MinRoomSide = 3;

        /// <summary>
        /// Wall cells required between two room interiors on the axis a corridor crosses. The minimum grows
        /// when either end carries a door, so two door leaves are never pressed back to back with no floor
        /// between them; three wall cells is a door, a floor cell, and a door.
        /// </summary>
        public const int MinWallGap = 3;

        public static int MinGapFor(bool doorFrom, bool doorTo) =>
            doorFrom || doorTo ? MinWallGap + 1 : MinWallGap;

        /// <summary>
        /// The result of a rasterization: the grid, plus the crawl routes the JSON asked for (already in world
        /// units, because the scene builder places crawlers from them).
        /// </summary>
        public sealed class Rasterized
        {
            public MazeGrid Grid;
            public readonly List<Vector2> Patrol = new List<Vector2>();
            public readonly List<string> Warnings = new List<string>();
        }

        public static Rasterized Rasterize(RoomLevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            level.Validate();

            var result = new Rasterized();
            int width = 0;
            int height = 0;
            foreach (RoomRectData room in level.rooms)
            {
                width = Mathf.Max(width, room.MaxX + 1);
                height = Mathf.Max(height, room.MaxY + 1);
            }

            // A wall ring all the way round, so nothing walkable touches the edge of the map.
            width += 2;
            height += 2;

            var cells = new char[width, height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    cells[x, y] = MazeGrid.Wall;
                }
            }

            foreach (RoomRectData room in level.rooms)
            {
                CarveRoom(cells, room);
            }

            foreach (CorridorData corridor in level.corridors)
            {
                Route(cells, level, corridor);
            }

            // Endpoints first: the spawn and the exit own their cells. Content is placed around them, so a
            // crawler whose first patrol beat is the entrance room cannot be deleted by the spawn marker
            // (and a sanctuary in the goal room cannot erase the exit).
            var used = new HashSet<Vector2Int>();
            PlaceEndpoint(cells, level, level.start, MazeGrid.Spawn, used, result.Warnings);
            PlaceEndpoint(cells, level, level.goal, MazeGrid.Exit, used, result.Warnings);
            PlaceContent(cells, level, used, result.Warnings);

            result.Grid = ToGrid(cells, level.cellSize);

            // A room the spawn cannot reach is a room nobody can enter: a broken level. Report it by letter
            // so a bad edit names what it stranded instead of failing three systems later.
            if (result.Grid.FindFirst(MazeGrid.Spawn, out Vector2Int spawn))
            {
                HashSet<Vector2Int> reachable = result.Grid.Reachable(spawn, doorsOpen: true);
                foreach (RoomRectData room in level.rooms)
                {
                    if (!reachable.Contains(new Vector2Int(room.CentreX + 1, room.CentreY + 1)))
                    {
                        result.Warnings.Add(level.name + ": room " + room.id +
                                            " is not reachable from the spawn");
                    }
                }
            }

            return result;
        }

        static void CarveRoom(char[,] cells, RoomRectData room)
        {
            int minX = room.MinX + 1;
            int minY = room.MinY + 1;
            for (int y = 0; y < room.h; y++)
            {
                for (int x = 0; x < room.w; x++)
                {
                    cells[minX + x, minY + y] = room.id[0];
                }
            }
        }

        /// <summary>
        /// Carves one corridor, trying the horizontal route first and the vertical second. A pair of rooms
        /// that faces each other on neither axis has no wall to hang a straight door in, and that is a
        /// level-file mistake, so it stops the build with the edge named.
        /// </summary>
        static void Route(char[,] cells, RoomLevelData level, CorridorData corridor)
        {
            RoomRectData a = level.FindRoom(corridor.from);
            RoomRectData b = level.FindRoom(corridor.to);

            if (TryRoute(cells, a, b, corridor, horizontal: true) ||
                TryRoute(cells, a, b, corridor, horizontal: false))
            {
                return;
            }

            throw new FormatException(level.name + ": corridor " + corridor.from + "->" + corridor.to +
                                      " cannot be routed. The two rooms must face each other across " +
                                      MinWallGap + " or more wall cells on one axis with at least one " +
                                      "cell of shared wall, so there is a straight line for a door.");
        }

        static bool TryRoute(char[,] cells, RoomRectData a, RoomRectData b, CorridorData corridor,
                             bool horizontal)
        {
            int aMinX = a.MinX + 1, aMinY = a.MinY + 1, aMaxX = a.MaxX + 1, aMaxY = a.MaxY + 1;
            int bMinX = b.MinX + 1, bMinY = b.MinY + 1, bMaxX = b.MaxX + 1, bMaxY = b.MaxY + 1;

            int startX, startY, endX, endY;

            if (horizontal)
            {
                bool aLeft = aMaxX < bMinX;
                bool bLeft = bMaxX < aMinX;
                if (!aLeft && !bLeft)
                {
                    return false;
                }

                int gap = aLeft ? bMinX - aMaxX - 1 : aMinX - bMaxX - 1;
                if (gap < MinGapFor(corridor.doorFrom, corridor.doorTo))
                {
                    return false;
                }

                int overlapLo = Mathf.Max(aMinY, bMinY);
                int overlapHi = Mathf.Min(aMaxY, bMaxY);
                if (overlapHi < overlapLo)
                {
                    return false;
                }

                int y = (overlapLo + overlapHi) / 2;
                if (aLeft)
                {
                    startX = aMaxX + 1;
                    endX = bMinX - 1;
                }
                else
                {
                    startX = aMinX - 1;
                    endX = bMaxX + 1;
                }

                startY = y;
                endY = y;
            }
            else
            {
                bool aBelow = aMaxY < bMinY;
                bool bBelow = bMaxY < aMinY;
                if (!aBelow && !bBelow)
                {
                    return false;
                }

                int gap = aBelow ? bMinY - aMaxY - 1 : aMinY - bMaxY - 1;
                if (gap < MinGapFor(corridor.doorFrom, corridor.doorTo))
                {
                    return false;
                }

                int overlapLo = Mathf.Max(aMinX, bMinX);
                int overlapHi = Mathf.Min(aMaxX, bMaxX);
                if (overlapHi < overlapLo)
                {
                    return false;
                }

                int x = (overlapLo + overlapHi) / 2;
                if (aBelow)
                {
                    startY = aMaxY + 1;
                    endY = bMinY - 1;
                }
                else
                {
                    startY = aMinY - 1;
                    endY = bMaxY + 1;
                }

                startX = x;
                endX = x;
            }

            if (!Claimable(cells, startX, startY, endX, endY))
            {
                return false;
            }

            Carve(cells, startX, startY, endX, endY, corridor);
            return true;
        }

        /// <summary>True when every cell on the line is still wall, so a corridor never cuts a room or another corridor.</summary>
        static bool Claimable(char[,] cells, int x0, int y0, int x1, int y1)
        {
            int dx = Math.Sign(x1 - x0);
            int dy = Math.Sign(y1 - y0);
            int x = x0;
            int y = y0;
            while (true)
            {
                if (cells[x, y] != MazeGrid.Wall)
                {
                    return false;
                }

                if (x == x1 && y == y1)
                {
                    return true;
                }

                x += dx;
                y += dy;
            }
        }

        /// <summary>
        /// Writes the corridor line: the first and last cells are doors when the edge asks for one, and the
        /// cells between are floor. The door at each end stands where the run meets the room's wall, which is
        /// exactly the straight one-cell mouth <see cref="GridLevel"/> requires.
        /// </summary>
        static void Carve(char[,] cells, int x0, int y0, int x1, int y1, CorridorData corridor)
        {
            int dx = Math.Sign(x1 - x0);
            int dy = Math.Sign(y1 - y0);
            int x = x0;
            int y = y0;
            bool first = true;

            while (true)
            {
                bool last = x == x1 && y == y1;
                char c = MazeGrid.Floor;
                if (first)
                {
                    c = Gate(corridor.doorFrom, corridor.lockedFrom);
                }
                else if (last)
                {
                    c = Gate(corridor.doorTo, corridor.lockedTo);
                }

                cells[x, y] = c;

                if (last)
                {
                    return;
                }

                x += dx;
                y += dy;
                first = false;
            }
        }

        static char Gate(bool door, bool locked) =>
            !door ? MazeGrid.Floor : locked ? MazeGrid.LockedDoor : MazeGrid.Door;

        // ---- Content ----

        static void PlaceContent(char[,] cells, RoomLevelData level, HashSet<Vector2Int> used,
                                 List<string> warnings)
        {
            if (level.content == null)
            {
                return;
            }

            foreach (ContentData item in level.content)
            {
                if (item == null || string.IsNullOrEmpty(item.kind))
                {
                    continue;
                }

                switch (item.kind)
                {
                    case "crawler":
                        PlaceCrawler(cells, level, item, used, warnings);
                        break;
                    case "box":
                        Place(cells, level, item.room, used, MazeGrid.Box, preferCorner: true, warnings);
                        break;
                    case "glass":
                        Place(cells, level, item.room, used, MazeGrid.Glass, preferCorner: false, warnings);
                        break;
                    case "noise":
                        Place(cells, level, item.room, used, MazeGrid.NoiseZone, false, warnings);
                        break;
                    case "sanctuary":
                        Place(cells, level, item.room, used, MazeGrid.Sanctuary, false, warnings);
                        break;
                    case "hollow":
                        Place(cells, level, item.room, used, MazeGrid.Hollow, false, warnings);
                        break;
                    case "valve":
                        Place(cells, level, item.room, used, MazeGrid.Valve, false, warnings);
                        break;
                    case "plate":
                        Place(cells, level, item.room, used, MazeGrid.ResonancePlate, false, warnings);
                        break;
                    case "pillar":
                        Place(cells, level, item.room, used, MazeGrid.Pillar, false, warnings);
                        break;
                    default:
                        warnings.Add(level.name + ": unknown content kind '" + item.kind + "'; skipped");
                        break;
                }
            }
        }

        static void Place(char[,] cells, RoomLevelData level, string roomId, HashSet<Vector2Int> used,
                          char marker, bool preferCorner, List<string> warnings)
        {
            RoomRectData room = level.FindRoom(roomId);
            if (room == null)
            {
                warnings.Add(level.name + ": content '" + marker + "' names room '" + roomId + "', which does not exist");
                return;
            }

            if (preferCorner)
            {
                foreach (Vector2Int cell in Corners(room))
                {
                    if (Free(cells, room, used, cell))
                    {
                        cells[cell.x, cell.y] = marker;
                        used.Add(cell);
                        return;
                    }
                }
            }

            if (PlaceEdgeOrAny(cells, room, used, marker))
            {
                return;
            }

            warnings.Add(level.name + ": room " + roomId + " has no free cell for '" + marker + "'");
        }

        static IEnumerable<Vector2Int> Corners(RoomRectData room)
        {
            yield return new Vector2Int(room.MinX + 1, room.MinY + 1);
            yield return new Vector2Int(room.MaxX + 1, room.MinY + 1);
            yield return new Vector2Int(room.MinX + 1, room.MaxY + 1);
            yield return new Vector2Int(room.MaxX + 1, room.MaxY + 1);
        }

        static bool PlaceEdgeOrAny(char[,] cells, RoomRectData room, HashSet<Vector2Int> used, char marker)
        {
            bool placed = false;
            for (int pass = 0; pass < 2 && !placed; pass++)
            {
                for (int y = room.MinY + 1; y <= room.MaxY + 1 && !placed; y++)
                {
                    for (int x = room.MinX + 1; x <= room.MaxX + 1 && !placed; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (!Free(cells, room, used, cell))
                        {
                            continue;
                        }

                        // First pass prefers a cell against a wall: the thing reads as placed in the room
                        // rather than floating in its middle. Second pass takes any free cell.
                        if (pass == 0 && !HugsWall(cells, cell))
                        {
                            continue;
                        }

                        cells[x, y] = marker;
                        used.Add(cell);
                        placed = true;
                    }
                }
            }

            return placed;
        }

        static bool HugsWall(char[,] cells, Vector2Int cell) =>
            cells[cell.x - 1, cell.y] == MazeGrid.Wall || cells[cell.x + 1, cell.y] == MazeGrid.Wall ||
            cells[cell.x, cell.y - 1] == MazeGrid.Wall || cells[cell.x, cell.y + 1] == MazeGrid.Wall;

        static bool Free(char[,] cells, RoomRectData room, HashSet<Vector2Int> used, Vector2Int cell) =>
            cell.x >= room.MinX + 1 && cell.x <= room.MaxX + 1 &&
            cell.y >= room.MinY + 1 && cell.y <= room.MaxY + 1 &&
            cells[cell.x, cell.y] == room.id[0] && !used.Contains(cell);

        /// <summary>
        /// A crawler walks the rooms in its patrol list. Repeated beats in one room are spread along that
        /// room's longest axis, so a creature told to walk room A three times gets a clear line across A
        /// instead of three attempts at the same centre cell. The first beat is the spawn, so a checkpoint
        /// reset puts the creature back on a cell it was always going to walk through.
        /// </summary>
        static void PlaceCrawler(char[,] cells, RoomLevelData level, ContentData item,
                                 HashSet<Vector2Int> used, List<string> warnings)
        {
            var rooms = item.patrol != null && item.patrol.Length > 0
                ? item.patrol
                : new[] { item.room };

            int index = 0;
            int first = 0;
            while (first < rooms.Length)
            {
                string roomId = rooms[first];
                int last = first + 1;
                while (last < rooms.Length && rooms[last] == roomId)
                {
                    last++;
                }

                RoomRectData room = level.FindRoom(roomId);
                if (room == null)
                {
                    warnings.Add(level.name + ": crawler patrol names room '" + roomId + "', which does not exist");
                    first = last;
                    continue;
                }

                int beats = last - first;
                for (int beat = 0; beat < beats; beat++)
                {
                    Vector2Int cell = FindFreeNear(cells, room, used, BeatCell(room, beats, beat));
                    if (cell.x < 0)
                    {
                        warnings.Add(level.name + ": room " + roomId + " has no free cell for a crawler");
                        continue;
                    }

                    cells[cell.x, cell.y] = index == 0 ? MazeGrid.Crawler : MazeGrid.Patrol;
                    used.Add(cell);
                    index++;
                }

                first = last;
            }
        }

        /// <summary>
        /// Where the nth of `beats` patrol cells in one room should sit: evenly spaced along the longer
        /// side, inset from the walls. Two beats are the two ends of a clear line; three add the middle.
        /// </summary>
        static Vector2Int BeatCell(RoomRectData room, int beats, int beat)
        {
            int loX = room.MinX + 1, hiX = room.MaxX + 1;
            int loY = room.MinY + 1, hiY = room.MaxY + 1;
            float t = (beat + 0.5f) / beats;
            return hiX - loX >= hiY - loY
                ? new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(loX, hiX, t)), room.CentreY + 1)
                : new Vector2Int(room.CentreX + 1, Mathf.RoundToInt(Mathf.Lerp(loY, hiY, t)));
        }

        static Vector2Int FindFreeNear(char[,] cells, RoomRectData room, HashSet<Vector2Int> used, Vector2Int want)
        {
            if (Free(cells, room, used, want))
            {
                return want;
            }

            for (int radius = 1; radius <= 3; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius)
                        {
                            continue;
                        }

                        var cell = new Vector2Int(want.x + dx, want.y + dy);
                        if (Free(cells, room, used, cell))
                        {
                            return cell;
                        }
                    }
                }
            }

            return new Vector2Int(-1, -1);
        }

        static void PlaceEndpoint(char[,] cells, RoomLevelData level, string roomId, char marker,
                                  HashSet<Vector2Int> used, List<string> warnings)
        {
            RoomRectData room = level.FindRoom(roomId);
            if (room == null)
            {
                warnings.Add(level.name + ": endpoint names room '" + roomId + "', which does not exist");
                return;
            }

            Vector2Int want = new Vector2Int(room.CentreX + 1, room.CentreY + 1);
            Vector2Int cell = FindFreeNear(cells, room, used, want);
            if (cell.x < 0)
            {
                warnings.Add(level.name + ": room " + roomId + " has no free cell for '" + marker + "'");
                return;
            }

            cells[cell.x, cell.y] = marker;
            used.Add(cell);
        }

        static MazeGrid ToGrid(char[,] cells, float cellSize)
        {
            int width = cells.GetLength(0);
            int height = cells.GetLength(1);
            var rows = new string[height];
            for (int y = 0; y < height; y++)
            {
                var chars = new char[width];
                for (int x = 0; x < width; x++)
                {
                    chars[x] = cells[x, y];
                }

                rows[y] = new string(chars);
            }

            return MazeGrid.FromBottomUpRows(rows, cellSize);
        }
    }
}
