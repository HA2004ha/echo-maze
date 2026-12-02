# Room-based levels (II–X) — the generation plan

**Status:** implemented 2026-12-03. **Written:** 2026-12-02.

This is the spec for rebuilding **chapters II–X as interconnected rooms joined by corridors**, while
keeping the whole structure maze-like — branching paths, dead-ends, occasional loops, one clear route
from start to goal — expressed architecturally (rooms = nodes, corridors = edges) instead of a
single-cell hedge maze.

Chapter **I the maze** (`Level01_Maze`) is **out of scope and stays a pure ASCII hedge maze**. The
**trials** are out of scope for this pass. The old ASCII generation path
(`Tools/level_forge.py` + the `Level0X_*.txt` grids for chapters II–X) is **retired** for these levels:
`MazeGrid.Parse` survives for chapter I only. The nine `.txt` grids have been deleted.

The shipped files and the commands that regenerate/validate them are listed in §7; §6 is the schema as
committed, which is narrower than the first draft (rooms are authored in cells and rasterized into the
existing `MazeGrid`, not as free world-space polylines).

---

## 0. Decisions locked, and what gets built

Locked with the design owner (2026-12-02), amended during implementation:

- **Representation:** a new **room-graph JSON** (one file per level) + a new **`RoomLevel` runtime
  builder** (sibling of `MazeLevel`). Rooms are axis-aligned **cell rectangles on a 10-cell lattice**,
  rasterized into the existing `MazeGrid` rather than authored as free world-space polygons.
- **Grid / world size:** the grid is derived from the room rectangles, and `cellSize` (2 m in every
  shipped level) converts cells to metres once, inside `MazeGrid`. There is no separate authored bounds.
- **Content:** fully assigned **per room** by the generator — crawler + patrol, glass, hollows, noise
  zones, sanctuaries, valves — from the §4 briefs. Resonance plates are supported by the rasterizer but
  no chapter asks for one.
- **The old ASCII path is retired for II–X.** No `level_forge.py`, no `.txt` grids for these chapters.

Two things get built:

| Piece | What it is | Replaces |
|---|---|---|
| **Room-graph JSON** (`Assets/Data/Levels/LevelNN_Name.json`) | room list on a cell lattice + kind, corridors with door ends, start/goal, per-room content | the `.txt` grid for chapters II–X |
| **`RoomLevel` runtime builder** (new, sibling of `MazeLevel`) | parses the JSON, rasterizes it to a `MazeGrid`, then builds colliders / zones / creatures at runtime | `MazeLevel` for chapters II–X |

Both front ends share `GridLevel`, which owns the wall/door/zone/camera build; `RoomDirector`, `RoomZone`
and `PlayerCameraRig.SetFrame` are reused unchanged for per-room camera framing.

---

## 1. Generation algorithm

### 1.1 Build the room graph first (topology)

**Approach: randomized DFS spanning tree over a coarse room-lattice, then add loop edges.** This is the
approach to use. Why it gives maze feel:

- A **spanning tree guarantees exactly one route** between any two rooms — the defining property of a
  maze (no trivial alternate highway).
- **DFS specifically** produces long winding branches and lots of dead-ends (it digs deep before
  backtracking). BFS or Kruskal spread evenly and read as an open dungeon.
- **Adding back 0–3 tree edges as loops** reintroduces a controlled amount of shortcut without
  collapsing the tree structure.

Steps:

1. Lay a coarse **lattice** of candidate room nodes (e.g. 4×3 nodes for a 12-room level). Each lattice
   node holds at most one room.
2. Pick a **start node** (an edge or corner).
3. Run **randomized DFS** from start over the lattice. Every tree edge becomes a corridor. The result is
   the spanning tree.
4. **Select the goal** as the tree node with maximum BFS distance from start (the "deepest" room), so the
   solution path is long.
5. **Add loop edges**: with probability `loopChance`, turn some non-tree lattice adjacencies into
   corridors. Cap at `maxLoops` per level. Reject any loop that would shorten the start→goal path below
   `minSolutionRooms` (§1.6).
6. **Classify rooms** by tree degree: degree 1 = dead-end / leaf; degree 2 = passage; degree ≥3 =
   junction / hub.

### 1.2 Room placement in grid cells (no overlaps)

Rooms are **axis-aligned cell rectangles on a 10-cell lattice**, authored in cells and rasterized.

1. Assign each lattice node a **room size class** (§2.2). Leaf / dead-end rooms trend small; junctions
   trend large. `room_forge.py` picks from 4×4 … 6×6; `MinRoomSide` is 3.
2. **Place on the lattice**: a node's rect is its lattice column/row multiplied by the 10-cell pitch, plus
   the room's own size. Two orthogonally adjacent rooms therefore have a gap of at least
   `10 − maxSide = 4` wall cells. That is the invariant the whole design rests on, and it is checked.
3. Because rooms sit on that pitch, overlap is impossible by construction. `RoomRasterizer` still carves
   each rect into a shared `char[,]` and throws by room id if a corridor cannot be routed, so a hand-edit
   that breaks the lattice fails loudly instead of silently overlapping.

### 1.3 Corridor routing

Corridors are **straight single-cell runs** between two facing room walls:

1. The route is **not authored**. For each graph edge the rasterizer tries the horizontal facing first,
   then the vertical: it needs the two room interiors to be separated by at least
   `MinGapFor(doorFrom, doorTo)` wall cells (`MinWallGap = 3`, or 4 when either end has a door) and to
   share at least one cell on the perpendicular axis.
2. It carves the run at the middle of that shared span. The first and last cells become door cells when
   the edge asks for one, and every cell between is floor.
3. **Corridor width is one cell.** A corridor that cut a room or another corridor is rejected by the
   `Claimable` check; the pair that can be routed neither way stops the build with the edge named.
4. Because rooms are on a 10-cell pitch with sides of 4–6, the ≤4-cell gap is large enough for every
   edge the generator can emit, so routing never fails on generated JSON — only on a bad hand-edit.
5. `width` in the JSON must be 1; `RoomLevelData.Validate` rejects anything else. The world width of that
   cell is `cellSize` (2 m in all nine levels), which keeps the passage walkable for the player and the
   crawler.

### 1.4 Adding maze flavor

- **Dead-end rooms** (degree 1, not start / goal) are the natural home for a **hollow**, a glass patch or a
  box. Optional secrets are not shipped: there is no door that bypasses the maze.
- **Long corridors** are straight runs of the full 4-cell gap, so they read as **halls** between rooms; the
  generator puts glass, noise zones and hollows in rooms rather than in the corridor cell.
- **Junction rooms** (degree ≥3) are **hubs**: larger, and they take the sanctuary / checkpoint.
- **Passage rooms** (degree 2) are the connective tissue; they stay 4×4–5×5 so they do not read as arenas.
- **The crawler** gets one room with three beats spread along its long axis. It does not patrol between
  rooms; see §2.5.

### 1.5 Order of operations

1. Topology (graph) → 2. goal selection → 3. loop edges → 4. room sizes → 5. lattice placement →
6. corridor routing (in `RoomRasterizer`) → 7. content assignment (endpoints first) → 8. rasterize →
9. validate (`Tools/check_rooms.py`) → 10. serialize JSON.

### 1.6 Edge cases

- **Corridor collisions:** `RoomRasterizer.Claimable` requires every cell of a run to still be wall, so a
  corridor can never cut a room or another corridor. If neither axis can be routed the build throws with
  the edge named; the generator's lattice invariant means this only happens on a bad hand-edit.
- **Rooms too close:** impossible on the 10-cell pitch with 4–6-cell rooms, so there is no separation pass
  to run. A hand-edit that breaks the pitch is caught by the routing failure above.
- **Loops trivializing the level:** a loop candidate is rejected when the start→goal room distance would
  drop below `max(3, treeDistance // 2)`, so a loop can be a shortcut but not a replacement for the walk.
- **Goal reachable without a door:** every level's goal edge carries a door; `check_rooms.py` blocks every
  door and asserts the goal is then unreachable.
- **Orphan rooms:** pruning keeps the tree connected, and `RoomLevelData` asserts every room is reachable
  from the start with doors open. `RoomRasterizer` also reports any room the spawn cannot reach.

---

## 2. Design rule set / constraints

### 2.1 Sizing and spacing (grid cells; `cellSize` 2 m in every shipped level)

| Parameter | Value | Why |
|---|---|---|
| Lattice pitch | 10 cells | rooms on adjacent nodes never touch |
| Room side | 4–6 cells (min 3) | readable chamber, holds a door mouth and content |
| Room gap between neighbours | ≥ 4 cells | `MinGapFor` is 3, or 4 when an end has a door |
| Corridor width | 1 cell (= `cellSize` m) | the rasterizer only routes single-cell passages |
| Wall ring | 1 cell, merged into wall runs | one collider per run in `GridLevel` |
| Per-level footprint | derived from the room rects (+2 ring) | 26×18 … 38×28 in the shipped nine |

### 2.2 Room-size mix (per level)

- **Hubs** (deg ≥3): 5×6 or 6×6. Entrance and goal: 5×5 or 6×5.
- **Passage rooms** (deg 2): 4×4 to 5×5.
- **Alcoves / dead-ends** (deg 1): 4×4.


### 2.3 Counts (per level, as shipped)

| Metric | Shipped band | Enforced by |
|---|---|---|
| Rooms | 5–12 (rising with chapter) | `tools/check_rooms.py` per-level config |
| Corridors (edges) | rooms − 1 + loops | same |
| Branch factor (mean degree) | 1.5–2.6 | `check_rooms.py`; `RoomLevelTests` |
| Dead-end rooms | ≥ 1 beyond start / goal | `check_rooms.py` |
| Loops | 0 (II–III) → 1 (IV–VII) → 2 (VIII–X) | `check_rooms.py` (0–2) |
| Solution length (start→goal, rooms) | ≥ 3; 4–6 in the shipped nine | `check_rooms.py` |
| Doors | ≥ 2 per level, ≥ 1 gating the goal | `check_rooms.py` |

### 2.4 Aesthetic rules

- **Cell-snapped**, axis-aligned. No organic / rotated rooms — the wave + wall-merge pipeline assumes
  axis-aligned `BoxCollider2D`, and the grid is the shared representation.
- **Door placement:** a door sits at an **end of a routed corridor**, in the wall cell where the run meets
  the room. Because the run is found where the two rooms share a perpendicular span, the door is on that
  span's middle line — straight in a one-cell passage, which is the only shape `Door` closes flush.
- **Junction treatment:** one corridor per edge. Degree ≥3 rooms therefore have one door on each of at
  least three of their walls.
- **Start room** and **goal room** are the two visually distinct set-pieces (the goal is behind a door and
  carries the `SoundLandmark`, and the final-light beat the story brief describes).

### 2.5 Gameplay rules

- Exactly one **start room** (`P`), one **goal room** (`E`).
- **Guaranteed solvable:** a start→goal path exists with doors open; with doors closed the goal is sealed
  (≥ 1 mandatory door).
- **No soft-locks:** a locked door `L` (chapter VI onward) is opened by a valve placed in a room reachable
  *before* it. `check_rooms.py` blocks every door and asserts the valve's room is still reachable.
- **Crawler patrols stay in one room.** The crawler has no pathfinding; a beat in another room would walk
  it through a wall. The generator emits three beats in one room and the rasterizer spreads them along
  that room's long axis. This replaces the earlier "patrol the spine" plan.
- Every content marker sits on reachable floor, and a room is only reused for content if it has a free
  cell left after the spawn and exit are placed.

---

## 3. Difficulty & progression curve, as shipped

Room count and the start→goal distance both rise with the chapter; the branch factor stays inside the
1.5–2.6 maze band. Measured by `Tools/check_rooms.py` (see §7 for the command):

| # | Rooms | Edges | Loops | Branch | Dead-ends | Junction rooms | Start→goal rooms |
|---|---|---|---|---|---|---|---|
| II | 5 | 4 | 0 | 1.60 | 2 | 0 | 4 |
| III | 6 | 5 | 0 | 1.67 | 2 | 0 | 5 |
| IV | 7 | 7 | 1 | 2.00 | 2 | 2 | 4 |
| V | 7 | 6 | 0 | 1.71 | 2 | 0 | 6 |
| VI | 8 | 8 | 1 | 2.00 | 1 | 1 | 5 |
| VII | 8 | 8 | 1 | 2.00 | 1 | 1 | 6 |
| VIII | 9 | 10 | 2 | 2.22 | 2 | 4 | 5 |
| IX | 10 | 11 | 2 | 2.20 | 2 | 4 | 5 |
| X | 12 | 13 | 2 | 2.17 | 2 | 4 | 6 |

Two honest notes about the curve:

- T1 (II–III) is a genuine **tree** — II is a path, III a short branch. That is deliberate: the first two
  chapters teach doors and glass before the graph offers a real choice.
- V's planned loop is **pruned**: the loop would have cut the 6-room walk to fewer rooms than the
  `max(3, treeDistance // 2)` floor, so the generator kept the tree. A second way round is worth more on a
  later chapter; here it would have made the level a corridor again.

---

## 4. Per-level design briefs (II–X), as shipped

Story names and threat lines come from `ChapterCatalog` prose, which is kept. Geometry and content are
generated from the briefs in `Tools/room_forge.py` (`CONFIGS` + `CONTENT`).

| # | Theme / feel | Rooms | Doors | Crawler room | Other content | Maze idea |
|---|---|---|---|---|---|---|
| **II Corridor** | one artery, a crawler pacing it | 5 | 2 | `H` | sanctuary, hollow, box | learn a door; the hallway |
| **III Flooded Wing** | ankle-deep, glass rings, no hunter yet | 6 | 2 | — | sanctuary, glass ×2, box | the floor is the threat |
| **IV Listening Room** | it counts your steps | 7 | 2 | `A` | sanctuary, glass, hollow, box | dead-end hiding; first hub |
| **V Sump Stairs** | down, and glass underfoot | 7 | 3 | `F` | sanctuary, glass ×3, box | glass discipline; three doors |
| **VI Boiler Run** | pipes carry sound farther | 8 | 3 (1 locked) | `B` | sanctuary, valve, glass, noise ×2, box | noise zones mask Listen |
| **VII Dry Well** | echo comes back wrong | 8 | 3 | `K` | sanctuary, glass, hollow ×2, box | two hollows, a real hub |
| **VIII Cold Store** | racks, three doors | 9 | 3 (1 locked) | `A` | sanctuary, valve, glass, box ×3 | valve-locked goal, boxes |
| **IX Floodgate** | gate barely holding | 10 | 4 (1 locked) | `I` | sanctuary, valve, glass ×2, noise, hollow, box | four gated edges |
| **X Sump** | the bottom; the longest walk | 12 | 4 (1 locked) | `I` | sanctuary ×2, valve, glass ×2, noise, hollow, box ×2 | everything at once |

Every crawler walks **three beats inside the one room named above**; the rasterizer spreads them along
that room's long axis. Each level from VI on has one **locked** goal edge opened by the single **valve**,
which sits in a room the start can reach with every door shut.

**Deviation from the first draft, stated plainly:** the level as built has no corridor "halls" with their
own `SoundLandmark` hum, and no stairwell/boiler-hall set-piece geometry. Corridors are the 4-cell straight
runs the rasterizer can carve, and every landmark is on a room (exit and sanctuaries). That is the
structural cost of rasterizing into the shared `MazeGrid` instead of authoring free world-space polylines;
it was accepted so the wall, door, camera and map code could be reused rather than duplicated.

---

## 5. Validation checklist

### 5.1 Automated per-level tests (`RoomLevelTests`, `ChapterLevelTests`, EditMode)

Implemented, all green:

1. **Parses** — the JSON loads, `RoomLevelData.Validate` accepts it, and the rasterizer produces no
   warnings (an unknown content kind is a warning, so this covers it; `kind` is not validated because the
   runtime never reads it).
2. **Connectivity** — every room is reachable from the start in the graph.
3. **Solvable** — a start→goal path exists (≥ 3 rooms).
4. **Door gates the goal** — the goal is unreachable with the doors closed and reachable when open.
5. **Lattice/routing legality** — every corridor rasterizes without cutting a room or another corridor;
   every door has a straight one-cell passage to stand in (`BuildDoors` would stop the build otherwise).
6. **No duplicate edges** — the graph is simple (checked by `Tools/check_rooms.py`).
7. **Content on reachable floor** — every marker names a room that exists and lands on its floor; spawn and
   exit own their cells.
8. **Crawler stays in one room** — every patrol beat names an existing room; the rasterizer's warnings list
   is empty, so no beat fell outside a room's floor.
9. **Determinism** — regenerating from the seed reproduces the committed JSON byte-for-byte.
10. **Catalogue** — chapter I keeps its ASCII `GridPath`; II–X point at `.json` with `archetype Rooms`, a
    readable `cellSize`, and a built scene.

A locked door is gated by a valve **by construction**: `room_forge.py` only marks a goal edge locked when
the level's `CONTENT` brief asks for a valve, and it places that valve in a room the start can reach. This
is a generator invariant rather than a separate test, so a hand-edit that breaks it would be caught by
items 2, 4 and 8.

### 5.2 "Maze feel" metrics (`Tools/check_rooms.py`, and the same bands in the tests)

| Metric | Definition | Enforced band |
|---|---|---|
| **Branch factor** | mean graph degree | 1.5–2.6 |
| **Dead-end count** | rooms of degree 1 | ≥ 1 |
| **Solution length** | start→goal room distance | ≥ 3 (4–6 shipped) |
| **Loop count** | corridors − (rooms − 1) | 0–2 |

A level outside the band fails the shell validator, so a seed change that opens the graph into an arena
cannot be committed silently.

If branch factor or dead-end ratio falls outside band, the level reads as an open arena — regenerate with
a different seed.

---

## 6. Data / representation spec

One JSON per level: `Assets/Data/Levels/LevelNN_Name.json`.

```jsonc
{
  "name": "Level04_ListeningRoom",
  "seed": 4,
  "cellSize": 2.0,            // world metres per grid cell; used by MazeGrid/camera math
  "start": "I",
  "goal":  "M",
  "rooms": [
    {
      "id": "A",              // one free map letter; reserved markers (D L C c E P G S R Z N V) are rejected
      "kind": "passage",      // entrance|goal|hub|passage|alcove|secret
      "x": 0, "y": 0,         // min corner in grid cells, on a 10-cell lattice
      "w": 5, "h": 4          // 4-6 cells a side (min 3)
    }
  ],
  "corridors": [
    {
      "from": "I", "to": "F",
      "width": 1,             // must be 1: the rasterizer only routes single-cell passages
      "doorFrom": false,      // a door at the I end
      "doorTo": false,        // a door at the F end
      "lockedFrom": false,    // a locked ('L') door at that end, opened by a valve
      "lockedTo": false
    }
  ],
  "content": [                // resolved to a cell inside the named room by RoomRasterizer
    { "kind": "crawler", "room": "A", "patrol": ["A", "A", "A"] },
    { "kind": "sanctuary", "room": "F" },
    { "kind": "glass", "room": "K" },
    { "kind": "hollow", "room": "A" },
    { "kind": "box", "room": "H" },
    { "kind": "noise", "room": "K" },
    { "kind": "valve", "room": "A" }
  ]
}
```

Room meaning:

- `x`, `y`, `w`, `h` are **cells**, not world units. `RoomRasterizer` carves the rectangle into a
  `MazeGrid` (with a one-cell wall ring), so the room the JSON describes and the room the engine builds
  cannot disagree. `cellSize` converts cells to metres once, in `MazeGrid`.
- `id` is written into the grid as that room's floor character. It must be a letter the map does not use
  for a marker; the generator picks from `ABFHIKMOQTUWXY`.
- A corridor names its two rooms and its door ends. The route itself is **not authored**: the rasterizer
  finds the facing walls and carves the straight run, throwing a named `FormatException` if the rooms do
  not face each other across at least `MinGapFor(...)` wall cells.
- `content` places set pieces and threats by room. `patrol` is an ordered list of beats; repeating a room
  id requests several beats **inside that room**, which the rasterizer spreads along the room's longer
  side so the crawler walks a clear line instead of crossing a wall or a doorway.

Room `kind` and `content` drive the `RoomLevel` builder, which maps them to the same runtime pieces
`MazeLevel` builds (`EchoSurface` walls, `Door`, `Sanctuary`, `NoisyFloor`, `NoiseZone`, `Hollow`,
`Crawler` + patrol, `Valve`, `ResonancePlate`, `SoundLandmark`, `LevelExit`, and `RoomZone` /
`RoomDirector` for the camera). `kind` is a **generator label only**: `room_forge.py` uses it to pick a room's size class (hub, alcove,
entrance, goal, passage). The runtime ignores it entirely — `GridLevel` derives camera zones from the room
letters it finds in the rasterized grid, so changing `kind` by hand changes nothing in play. The
`RoomKind` enum and `RoomRectData.ParsedKind` exist for a hand-authored level to branch on; no shipped code
reads them.

**Seed handling:** each level has a fixed `seed`. The generator is a pure function `seed → JSON`. The
**committed JSON is the shipped artifact** (the same contract as the old committed `.txt`); the seed
exists so a designer can regenerate or repair deterministically, not so the game generates at runtime.
Manual overrides are allowed by hand-editing the JSON after generation — validation still applies to the
committed file, and `python3 Tools/room_forge.py` will overwrite them, so a hand-edit should either change
the seed/brief or be made after the last regeneration.

Regenerating is byte-identical: `python3 Tools/room_forge.py` on the committed tree produces no diff, and
`python3 Tools/check_rooms.py` exits 0 with all nine levels inside the maze bands.

---

## 7. What shipped

| Piece | File |
|---|---|
| JSON schema, validation, graph queries | `Assets/Scripts/Runtime/Levels/RoomLevelData.cs` |
| Shared grid builder (walls, doors, zones, camera, spawn) | `Assets/Scripts/Runtime/Levels/GridLevel.cs` |
| ASCII subclass (chapter I only) | `Assets/Scripts/Runtime/Levels/MazeLevel.cs` |
| Room-graph runtime level + crawler/hollow placement | `Assets/Scripts/Runtime/Levels/RoomLevel.cs` |
| Rooms/corridors/content → `MazeGrid` | `Assets/Scripts/Runtime/Levels/RoomRasterizer.cs` |
| Seeded generator (`seed → JSON`) | `Tools/room_forge.py` |
| Unity-free validator (routing, connectivity, maze metrics) | `Tools/check_rooms.py` |
| Nine committed levels | `Assets/Data/Levels/Level02_Corridor.json` … `Level10_Sump.json` |
| Catalogue + scene pipeline | `ChapterStory.cs`, `ChapterSceneSetup.cs`, `SceneKit.EnsureRoomLevel` |
| EditMode proof | `Assets/Tests/EditMode/RoomLevelTests.cs`, `ChapterLevelTests.cs` |
| PlayMode proof (end map draws the floor) | `Assets/Tests/PlayMode/VictoryMapRevealTests.cs` |

Regenerate and validate without opening Unity:

```sh
python3 Tools/room_forge.py      # rewrites the nine JSONs from their seeds
python3 Tools/check_rooms.py     # routing, connectivity, doors, branch/dead-end/loop solution bands
```

Then rebuild the scenes with **Tools / Echo Maze / Build Everything** (menu) or the `Build Everything`
command used by the editor tests. The committed JSON is the shipped artifact: hand-edits are allowed and
are checked by `check_rooms.py` plus the EditMode tests.

### Notes from implementation

- The first draft authored free world-space room rectangles and polylines. The shipped version authors
  cell rectangles on a 10-cell lattice and lets `RoomRasterizer` produce the existing `MazeGrid`, so the
  tested door/wall/camera code is reused rather than duplicated.
- Loop edges are rejected when they would shorten the start→goal route below three rooms; a loop is a
  shortcut or a second way round, not a replacement for the maze.
- A crawler patrol must stay inside one room. The generator emits three repeated beats and the rasterizer
  spreads them along the room's longer axis; a patrol that leaves the room would ask a creature with no
  pathfinding to walk through a wall.
- The victory map asks for `GridLevel`, not `MazeLevel`, and `VictoryMapGraphic` requires a
  `CanvasRenderer` on its own type. Without either, the room chapters (and a custom graphic in general)
  render an empty atlas frame with no map inside it.

---

## 8. Open questions

- **Rooms vs. halls as camera zones.** `RoomDirector` frames one room at a time; corridors are not their
  own zone today. With the shipped 4-cell runs (8 m) the camera cuts between two room frames as the player
  crosses, which is acceptable but is the first thing to look at in a readability pass. Making each
  corridor a zone would fix it; nobody has done it.
- **Per-level footprint cap.** The largest shipped level is 38 × 28 cells (76 × 56 m at `cellSize` 2). If
  a hard cap is wanted for performance, clamp the room count in `CONFIGS`; the rasterizer itself has no
  limit.
- **Unused room kinds.** `RoomKind.Secret` parses and validates, and `RoomRasterizer` supports `plate` and
  `pillar` content, but no shipped level uses them. They are escape hatches for a hand-authored level,
  not part of the generated set.
