# Levels — the ten chapters, three trials, and how to add the next one

The run is **ten chapters**, from a room with nothing in it to the sump, plus **three trials** outside the
ladder. Every room comes from a file the scene builder turns into colliders: chapters II–X are room graphs,
chapter I is an ASCII hedge maze. This document is the part that has
to survive a half-finished branch: what is written by hand, what is generated, and the commands that rebuild
everything. The per-room admin pack is [LEVELS/README.md](LEVELS/README.md), with one page per room in
English and Persian.

- The story, the order, the difficulty and the map of each chapter: `Assets/Scripts/Runtime/Gameplay/ChapterStory.cs`
- The trials: `TrialCatalog` in the same file
- The maps: `Assets/Data/Levels/LevelNN_*.json` (II–X), `Level01_Maze.txt`, `TrialNN_*.txt`
- The generators: `Tools/room_forge.py` (room graphs) and `Tools/level_forge.py` (ASCII first drafts)
- The validator for room graphs: `Tools/check_rooms.py`
- The scene builder: `Assets/Scripts/Editor/ChapterSceneSetup.cs`

> **Chapters II–X are rooms now.** They are **interconnected rooms joined by corridors** (a
> room-graph, still maze-like), built from a per-level JSON by the `RoomLevel` runtime builder and
> rasterized into the same `MazeGrid` chapter I uses. Chapter I the maze stays a pure ASCII hedge maze;
> the `level_forge.py` / `.txt` path is retired for II–X and those nine grids are deleted. The plan and
> the shipped schema/tooling are in [LEVELS/ROOM_GENERATION.md](LEVELS/ROOM_GENERATION.md).

## The ladder

| # | scene | room | grid | size | camera | shares it | grade |
|---|-------|------|------|------|--------|-----------|-------|
| I | `Level01_Maze` | the maze | `Level01_Maze.txt` | — | 6 | nothing | tutorial |
| II | `Level02_Corridor` | the corridor | `Level02_Corridor.json` | 27×18 | auto | one crawler, sanctuary, hollow, box | easy |
| III | `Level03_FloodedWing` | the flooded wing | `Level03_FloodedWing.json` | 26×18 | auto | glass, sanctuary, box | easy |
| IV | `Level04_ListeningRoom` | the listening room | `Level04_ListeningRoom.json` | 28×27 | auto | crawler, sanctuary, hollow, glass, box | medium |
| V | `Level05_SumpStairs` | the sump stairs | `Level05_SumpStairs.json` | 27×27 | auto | crawler, sanctuary, glass, box | medium |
| VI | `Level06_BoilerRun` | the boiler run | `Level06_BoilerRun.json` | 37×17 | auto | crawler, sanctuary, valve, glass, two noise zones | medium |
| VII | `Level07_DryWell` | the dry well | `Level07_DryWell.json` | 37×17 | auto | crawler, sanctuary, two hollows, glass | hard |
| VIII | `Level08_ColdStore` | the cold store | `Level08_ColdStore.json` | 27×27 | auto | crawler, sanctuary, valve, glass, three boxes | hard |
| IX | `Level09_Floodgate` | the floodgate | `Level09_Floodgate.json` | 38×28 | auto | crawler, sanctuary, valve, glass, noise zone, hollow | hard |
| X | `Level10_Sump` | the sump | `Level10_Sump.json` | 37×28 | auto | crawler, two sanctuaries, valve, glass, noise zone, hollow | brutal |

Difficulty climbs in one direction only; `ChapterLevelTests.TheLadder_OnlyEverGetsHarder` fails the suite if a
new chapter is inserted out of order.

The three trials are deliberately outside that ladder: they are single sittings with their own page and their
own `echo.trial.*` progress keys.

| # | scene | room | archetype | objective |
|---|-------|------|-----------|-----------|
| T1 | `Trial01_Quarters` | the quarters | rooms | find the valve in J, open the locked door L into K |
| T2 | `Trial02_Vigil` | the vigil | holdout | stay in the `Z` ring for 60 s; the count opens L |
| T3 | `Trial03_BellRoom` | the bell room | resonance | light the three `R` plates; they open L |

## Lanterns

The room places no light for you. Each chapter puts **two lamps in the player's pack, three in the hard and
brutal rooms** (`LevelSceneKit.LampsFor`, written into the scene by `LevelSceneKit.BuildChrome`), and the
player decides where they go: `Q` sets one down where the body is standing.

A placed lamp is fixed. There is no carrying, no picking it up and no moving it afterwards — that is the
trade the mechanic is built on, because light makes no noise: it is the only way to read part of a room for
free, and the price is that it cannot follow you. It draws every wall within `lanternRevealRadius` (5.5 m) in
warm light, fades what it draws towards the edge of that circle, and keeps it for the rest of the run. The
walls past its reach stay dark, so a lamp is a place you chose, not a map.

The budget is `LanternStock`, pure and EditMode-tested; the spending is `LanternKit`; the drawing is
`Lantern`. A death does not refill the pack: the room is meant to be solved with what it gave you.

## Adding a chapter — three edits

1. **Make the map.** For a room chapter, add a brief to `Tools/room_forge.py` (seed, lattice size, room
   count, loops, content) and run it, or hand-author the JSON beside the others:

   ```sh
   python3 Tools/room_forge.py
   python3 Tools/check_rooms.py
   ```

   The generator builds a seeded spanning tree over a coarse room lattice, prunes it to the chapter's room
   count, adds safe loops, assigns content per room, and validates its own output. The committed JSON is the
   artefact; hand-edits are checked by the same validator. For an ASCII map (chapter I or a special room),
   copy a `.txt` and draw it, or ask `Tools/level_forge.py` for a first draft.

2. **Add one entry** to `chapters` in `ChapterStory.cs`, in the position the chapter is played:

   ```csharp
   new ChapterStory(
       "Level11_Cistern", "XI", "the cistern", "one line about the room",
       "the line the HUD whispers when the chapter opens",
       "the sentence that leads into the next room",
       "what the room leaves behind once it has been walked",
       ChapterDifficulty.Hard, "one line naming what shares the room",
       archetype: LevelArchetype.Rooms,
       roomPath: "Assets/Data/Levels/Level11_Cistern.json"),
   ```

   Nothing else needs to know the chapter exists: the flow's order, the build scene list, the story page's
   rail node, the guide, and the scene itself all come from this entry.

3. **Rebuild.**

   ```
   "/home/<you>/Unity/Hub/Editor/6000.6.3f1-x86_64/Editor/Unity" -batchmode -quit -projectPath . \
       -executeMethod EchoMaze.EditorTools.GameBootstrap.BuildEverything -logFile Logs/bootstrap.log
   ```

   or, in the editor, `Tools ▸ Echo Maze ▸ Build Everything`. That is the whole loop. `Build Chapter Scenes`
   alone rebuilds only the grid chapters and trials, which is faster while iterating on one room.

## Adding a trial or an archetype

A trial is a `ChapterStory` entry in `TrialCatalog` with `kind: LevelKind.Trial`. It needs a map, a
`DocPath`, an archetype and a `goalSeconds` (only holdout reads it). The `trials` button on the menu opens the
page; a trial opens when the story chapter that introduces its vocabulary is walked (`UnlockChapter` in
`TrialCatalog`).

- `Rooms`: put one free capital letter (`A`–`Z`, except the reserved markers) in each chamber. The camera
  frames the room the body is in.
- `Holdout`: put `Z` cells in the ring and `L` on the exit. The `HoldoutObjective` opens the door after
  `goalSeconds` inside the ring.
- `Resonance`: put `R` cells on the floor. The first answers a shout, the second the F pulse, the third any
  echo. All of them open the doors.

The one-page admin rules for each shape are [LEVELS/AUTHORING.md](LEVELS/AUTHORING.md).

## The legend

The header of every map repeats this. `;` starts a comment line.

```
#  wall            .  floor           P  player spawn (exactly one)
E  exit            D  door            L  locked door (opened by the room)
S  sanctuary       G  glass           o  pillar          b  wooden box
C  crawler spawn   c  crawler waypoint    h  hollow (hides a quiet player)
V  valve           R  resonance plate    Z  holdout ring
N  noise zone      A–Z (free letters) a room seed for the room-by-room camera
```

`C`, `c` and `h` are placed by the scene builder rather than by the level's runtime code, because a creature
carries audio and serialized tuning that a runtime `AddComponent` cannot author: `ChapterSceneSetup` reads the
map, puts one crawler at each `C` walking every `c` in file order, and one hollow at each `h`. The grid parser
treats all three as floor, so the walls, the wave and the player see nothing different.

Rules the tests hold a map to (`Assets/Tests/EditMode/ChapterLevelTests.cs`):

- exactly one `P`, one `E`, and both reachable with the doors open;
- **if the map has a door, the exit must be unreachable with the doors closed** — a door beside the route, not
  on it, teaches nothing;
- every `C`, `c`, `h`, `S` and `G` is on floor the player can also reach, so nothing is authored into a sealed
  pocket;
- the map parses, the spawn is not inside a wall, and the chapter's scene exists on disk.

## The story page

`Boot` carries the chapters page: one rail node per catalogue entry and a dossier for the selected room, with
the selected node's best run stamped on it. It is drawn by `UiKit.EnsureChapterSelect` (layout, generated from
`ChapterCatalog.Count`) and written at runtime by `ChapterSelectPanel` (state), and the light that walks down
the rail is `ChapterRailPulse`. Adding a chapter needs no work on that page.

## If this work stops halfway

Everything committed is committed in stages so a different machine can continue:

1. `feat(story)` — the chapters page and the saved run, with two chapters.
2. `feat(levels)` — the catalogue, the ten maps, the generic chapter scene builder, the new markers.
3. `feat(ui)` — the rail-and-dossier page, the pulse, the guide's new card.
4. `docs(levels)` — this file, the README and STATUS.

If you inherit a branch after (2) and before (3): the catalogue and the maps are complete and the scenes build,
but the menu still draws the old three-row page, which references fields the new panel no longer has. Re-run
`Build Everything` after taking the UI in (3) — the page is generated, so there is nothing to repair by hand.

If the maps are there and the scenes are not, `Build Everything` makes them. If a map is missing, the builder
logs the file name and leaves the scene empty rather than shipping a room with no floor.

## Checks

```
# scenes, build list, player settings
"-executeMethod" EchoMaze.EditorTools.GameBootstrap.BuildEverything

# the maps, the story, the trials and the page wiring
"-runTests" "-testPlatform" EditMode "-testResults" Logs/editmode.xml

# the real thing, with the story and trials pages captured
./Builds/StandaloneLinux64/echo-maze.x86_64 -echo-shot out.png -echo-chapters -echo-quit
./Builds/StandaloneLinux64/echo-maze.x86_64 -echo-shot trials.png -echo-trials -echo-quit

# one room, with a lamp placed, for an admin screenshot
./Builds/StandaloneLinux64/echo-maze.x86_64 -echo-scene Trial01_Quarters \
    -echo-to-lantern -echo-shot out.png -echo-quit
```

In the editor, **Tools ▸ Echo Maze ▸ Level Studio** selects a room, opens its generated scene, rebuilds
one scene, opens its admin page and validates the map's `P`/`E` and door rule.
