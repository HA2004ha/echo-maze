using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoMaze.Levels
{
    /// <summary>What a room is for. The type changes content defaults and the camera's set-pieces, not the wall.</summary>
    public enum RoomKind
    {
        Entrance,
        Goal,
        Hub,
        Passage,
        Alcove,
        Secret
    }

    /// <summary>
    /// One rectangle of floor, in grid cells, plus the letter the camera names it by.
    ///
    /// Cell coordinates, not world units, on purpose: `MazeGrid` centres the whole map on the origin and
    /// derives world positions from cell indices, so authoring in cells means the JSON and the built maze
    /// cannot disagree about where a room is. `cellSize` turns cells into metres once, in `MazeGrid`.
    /// </summary>
    [Serializable]
    public sealed class RoomRectData
    {
        public string id;
        public string kind;
        public int x;
        public int y;
        public int w;
        public int h;

        public int MinX => x;
        public int MinY => y;
        public int MaxX => x + w - 1;
        public int MaxY => y + h - 1;

        public int CentreX => x + w / 2;
        public int CentreY => y + h / 2;

        public bool Contains(int cx, int cy) => cx >= MinX && cx <= MaxX && cy >= MinY && cy <= MaxY;

        public bool Overlaps(RoomRectData other) =>
            MinX <= other.MaxX && MaxX >= other.MinX && MinY <= other.MaxY && MaxY >= other.MinY;

        public RoomKind ParsedKind
        {
            get
            {
                switch (kind?.ToLowerInvariant())
                {
                    case "entrance": return RoomKind.Entrance;
                    case "goal": return RoomKind.Goal;
                    case "hub": return RoomKind.Hub;
                    case "alcove": return RoomKind.Alcove;
                    case "secret": return RoomKind.Secret;
                    default: return RoomKind.Passage;
                }
            }
        }
    }

    /// <summary>
    /// One corridor: the rooms it joins and whether each end is a door. The route itself is not authored —
    /// <see cref="RoomRasterizer"/> picks the L between the two facing walls, so a room moved by hand routes
    /// itself rather than leaving a stale polyline behind.
    /// </summary>
    [Serializable]
    public sealed class CorridorData
    {
        public string from;
        public string to;

        /// <summary>Clear span in cells. Must be one: a wider corridor has no wall to stand a leaf in.</summary>
        public int width = 1;

        /// <summary>True when the end at <see cref="from"/> is a door cell ('D') rather than open floor.</summary>
        public bool doorFrom;

        /// <summary>True when the end at <see cref="to"/> is a door cell ('D').</summary>
        public bool doorTo;

        /// <summary>True when the door at <see cref="from"/> is locked ('L') until a valve opens it.</summary>
        public bool lockedFrom;

        public bool lockedTo;
    }

    /// <summary>
    /// One placed thing: a sanctuary, a crate, a crawler. `room` is the room it lives in; `patrol` is the
    /// ordered list of rooms the crawler walks for `kind: crawler`. Content is resolved to a cell inside the
    /// named room by the rasterizer, so a designer says "glass in B" rather than counting cells.
    /// </summary>
    [Serializable]
    public sealed class ContentData
    {
        public string kind;
        public string room;
        public string[] patrol;
    }

    /// <summary>
    /// A room-graph level, and the only place that knows what the JSON fields mean.
    ///
    /// This is the structured replacement for the ASCII grid of chapters II–X: rooms are nodes with a
    /// rectangle, corridors are edges, and the topology is still a maze (one start, one goal, branching,
    /// dead-ends, a few loops). It is parsed with <see cref="JsonUtility"/>, so the schema is plain public
    /// fields and lists rather than a hand-written JSON reader — the same contract the rest of the project
    /// uses for ScriptableObjects.
    ///
    /// The parse is pure (no engine objects beyond the structs Unity already needs) because the questions
    /// that decide whether a level is playable — is it connected, is the goal reachable, is it gated — have
    /// to be answered in an EditMode test from the committed file, not by walking the room.
    /// </summary>
    [Serializable]
    public sealed class RoomLevelData
    {
        public string name;
        public int seed;
        public float cellSize = 2f;
        public string start = "A";
        public string goal = "B";
        public RoomRectData[] rooms = Array.Empty<RoomRectData>();
        public CorridorData[] corridors = Array.Empty<CorridorData>();
        public ContentData[] content = Array.Empty<ContentData>();

        public static RoomLevelData Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                throw new FormatException("empty room level");
            }

            var data = JsonUtility.FromJson<RoomLevelData>(json);
            if (data == null)
            {
                throw new FormatException("room level JSON did not parse");
            }

            data.Validate();
            return data;
        }

        public RoomRectData FindRoom(string id)
        {
            if (rooms == null)
            {
                return null;
            }

            foreach (RoomRectData room in rooms)
            {
                if (room != null && room.id == id)
                {
                    return room;
                }
            }

            return null;
        }

        /// <summary>
        /// The rules a level must satisfy before the rasterizer touches it. Every message names the room or
        /// the edge, because "invalid level" three systems later is how a typo becomes a day of debugging.
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new FormatException("room level has no name");
            }

            if (cellSize < 0.5f)
            {
                throw new FormatException(name + ": cellSize must be at least 0.5, was " + cellSize);
            }

            if (rooms == null || rooms.Length == 0)
            {
                throw new FormatException(name + ": no rooms");
            }

            var ids = new HashSet<string>();
            for (int i = 0; i < rooms.Length; i++)
            {
                RoomRectData room = rooms[i];
                if (room == null)
                {
                    throw new FormatException(name + ": room " + i + " is null");
                }

                if (string.IsNullOrEmpty(room.id) || room.id.Length != 1)
                {
                    throw new FormatException(name + ": room " + i + " has id '" + room.id +
                                              "'; ids are one capital letter");
                }

                if (!MazeGrid.IsRoomSeed(room.id[0]))
                {
                    throw new FormatException(name + ": room id '" + room.id +
                                              "' is a reserved map marker and cannot name a room");
                }

                if (!ids.Add(room.id))
                {
                    throw new FormatException(name + ": room id '" + room.id + "' appears twice");
                }

                if (room.w < RoomRasterizer.MinRoomSide || room.h < RoomRasterizer.MinRoomSide)
                {
                    throw new FormatException(name + ": room " + room.id + " is " + room.w + "x" + room.h +
                                              ", smaller than " + RoomRasterizer.MinRoomSide);
                }

                if (room.x < 0 || room.y < 0)
                {
                    throw new FormatException(name + ": room " + room.id + " starts at (" + room.x + "," +
                                              room.y + "); coordinates are non-negative cells");
                }

                for (int j = i + 1; j < rooms.Length; j++)
                {
                    if (room.Overlaps(rooms[j]))
                    {
                        throw new FormatException(name + ": rooms " + room.id + " and " + rooms[j].id +
                                                  " overlap");
                    }
                }
            }

            if (!ids.Contains(start))
            {
                throw new FormatException(name + ": start room '" + start + "' is not a room");
            }

            if (!ids.Contains(goal))
            {
                throw new FormatException(name + ": goal room '" + goal + "' is not a room");
            }

            if (start == goal)
            {
                throw new FormatException(name + ": start and goal are the same room '" + start + "'");
            }

            if (corridors == null)
            {
                throw new FormatException(name + ": no corridors list");
            }

            var edges = new HashSet<string>();
            foreach (CorridorData corridor in corridors)
            {
                if (corridor == null)
                {
                    throw new FormatException(name + ": a corridor is null");
                }

                if (!ids.Contains(corridor.from) || !ids.Contains(corridor.to))
                {
                    throw new FormatException(name + ": corridor " + corridor.from + "->" + corridor.to +
                                              " names a room that does not exist");
                }

                if (corridor.from == corridor.to)
                {
                    throw new FormatException(name + ": corridor " + corridor.from + "->" + corridor.to +
                                              " joins a room to itself");
                }

                if (corridor.width != 1)
                {
                    throw new FormatException(name + ": corridor " + corridor.from + "->" + corridor.to +
                                              " is " + corridor.width + " cells wide; a door needs a 1-cell corridor");
                }

                string key = corridor.from + ">" + corridor.to;
                string reverse = corridor.to + ">" + corridor.from;
                if (!edges.Add(key) || edges.Contains(reverse))
                {
                    throw new FormatException(name + ": corridor " + corridor.from + "->" + corridor.to +
                                              " is declared twice");
                }
            }
        }

        // ---- Queries used by validation, the rasterizer and the tests. All pure graph work. ----

        /// <summary>Adjacency over the corridor list, keyed by room id.</summary>
        public Dictionary<string, List<string>> Adjacency()
        {
            var map = new Dictionary<string, List<string>>();
            foreach (RoomRectData room in rooms)
            {
                map[room.id] = new List<string>();
            }

            foreach (CorridorData corridor in corridors)
            {
                map[corridor.from].Add(corridor.to);
                map[corridor.to].Add(corridor.from);
            }

            return map;
        }

        /// <summary>Rooms reachable from <paramref name="from"/>, walking every corridor.</summary>
        public HashSet<string> ReachableFrom(string from)
        {
            Dictionary<string, List<string>> map = Adjacency();
            var seen = new HashSet<string> { from };
            var queue = new Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                string room = queue.Dequeue();
                foreach (string next in map[room])
                {
                    if (seen.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return seen;
        }

        /// <summary>
        /// True when the goal can be reached without passing a door. A level must be solvable with the doors
        /// open, and this answers the opposite question — the pre-door state — which the tests need to prove
        /// the door actually gates the exit.
        /// </summary>
        public HashSet<string> ReachableIgnoringDoors(string from)
        {
            Dictionary<string, List<string>> map = Adjacency();
            var seen = new HashSet<string> { from };
            var queue = new Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                string room = queue.Dequeue();
                foreach (string next in map[room])
                {
                    if (!IsGated(room, next) && seen.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return seen;
        }

        /// <summary>True when the edge between two rooms carries a door on either end.</summary>
        public bool IsGated(string a, string b)
        {
            foreach (CorridorData corridor in corridors)
            {
                if (corridor.from == a && corridor.to == b)
                {
                    return corridor.doorFrom || corridor.doorTo;
                }

                if (corridor.from == b && corridor.to == a)
                {
                    return corridor.doorFrom || corridor.doorTo;
                }
            }

            return false;
        }

        /// <summary>Shortest room hops from start to goal, or -1 when the goal is unreachable.</summary>
        public int SolutionRooms()
        {
            Dictionary<string, List<string>> map = Adjacency();
            var distance = new Dictionary<string, int> { [start] = 0 };
            var queue = new Queue<string>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                string room = queue.Dequeue();
                if (room == goal)
                {
                    return distance[room];
                }

                foreach (string next in map[room])
                {
                    if (!distance.ContainsKey(next))
                    {
                        distance[next] = distance[room] + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            return -1;
        }

        /// <summary>Mean graph degree: the "branch factor" maze-feel metric.</summary>
        public float BranchFactor()
        {
            int degree = 0;
            foreach (CorridorData corridor in corridors)
            {
                degree += 2;
            }

            return rooms.Length == 0 ? 0f : (float)degree / rooms.Length;
        }
    }
}
