# I — the maze

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level01_Maze` |
| kind | story chapter |
| archetype | Maze |
| grade | tutorial |
| grid | 21 × 15 |
| camera size | 6 |
| lamps | 2 |
| threat | nothing in here reacts to you. only the floor does |
| map / build | `Assets/Data/Levels/Level01_Maze.txt` |

## Design intent / هدف طراحی
The tutorial. It teaches the language of the wave with no creature in it: a flat wall, a round pillar, a box corner, a door that gates the exit, a glass run, and one lamp.

**فارسی:** این اتاق آموزش است و هیچ دشمنی ندارد. مسیر خروج از یک در می‌گذرد، پس در نباید دور زده شود. شیشه‌ها و ستون و جعبه برای آموزش شکل موج هستند.

## Map / نقشه
```text
#####################
#.......#..........E#
#.#.#.###.#.#######.#
#...#.#...#.....#...#
#.#.###.#.#####.#.###
#.#.........#...#.#.#
#.###########.#.#.#.#
#......S#.D.#.#.....#
#########.#.#.###.###
#.......#.#.....#b..#
#.#####.#.#.#.#.#.#.#
#.#...#...#..o....#.#
#.#.#.#######.###.#.#
#P#.#GGG............#
#####################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (1, 1) |
| `G` | glass | (5, 1) |
| `G` | glass | (6, 1) |
| `G` | glass | (7, 1) |
| `o` | pillar | (13, 3) |
| `b` | box | (17, 5) |
| `S` | sanctuary | (7, 7) |
| `D` | door | (10, 7) |
| `E` | exit | (19, 13) |

## Route for the admin / مسیر پیشنهادی
Follow the left wall from the spawn until the sanctuary, open the single door in the middle band, then follow the top wall to the exit. The glass run on the spawn row is the first place a step is loud.

## Admin editing / ویرایش توسط ادمین
Edit `Level01_Maze.txt`; the door must stay on the only route to the exit. Do not add a crawler: this room is the only one without one.

1. Edit the map or scene builder named above.
2. Keep `P` and `E` on floor, and make the exit unreachable while its door is closed.
3. Rebuild only the scenes:

```
"/home/<you>/Unity/Hub/Editor/6000.6.3f1-x86_64/Editor/Unity" -batchmode -quit -projectPath . \
  -executeMethod EchoMaze.EditorTools.ChapterSceneSetup.BuildAll -logFile Logs/chapters.log
```

Or use **Tools ▸ Echo Maze ▸ Build Everything** for the full rebuild.

## Tuning / تنظیم
- Wave, hearing, cooldown, lamp reach: `Assets/Data/Echo/EchoTuning.asset` (`EchoTuningProfile`).
- Lamps per room: `LevelSceneKit.LampsFor` (2/3 by grade).
- Holdout duration: `ChapterStory.goalSeconds` on the trial entry.
- Resonance thresholds: `MazeLevel.BuildResonance`.

## Acceptance / پذیرش
- [ ] The map parses and `P`/`E` exist.
- [ ] The exit is unreachable with every door closed (for a gated room).
- [ ] Every `C`, `c`, `h`, `S`, `G`, `R`, `Z`, `V` is on reachable floor.
- [ ] The room has a loop, a hiding option, and a door or a hollow within about 20–30 seconds of travel.
- [ ] The scene builds and the EditMode suite is green.
- [ ] کپچر نهایی از بازیکن گرفته شده و مسیر بدون راهنما قابل انجام است.
