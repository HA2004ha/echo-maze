# VIII — the cold store

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level08_ColdStore` |
| kind | story chapter |
| archetype | Maze |
| grade | hard |
| grid | 27 × 19 |
| camera size | 6 |
| lamps | 3 |
| threat | a crawler among racks where nothing echoes twice the same way |
| map / build | `Assets/Data/Levels/Level08_ColdStore.txt` |

## Design intent / هدف طراحی
Three doors and a rack maze. The player must decide which doors to open and which to leave closed as a barrier.

**فارسی:** سه در و یک انبار قفسه‌ای. بازیکن باید تصمیم بگیرد کدام درها را باز کند و کدام را به عنوان سد ببندد. شکاف قفسه‌ها باید حداقل یک سلول باشد.

## Map / نقشه
```text
###################.#######
#ED...........#..G#.......#
#######.#####.#.#.#####.###
#.#...#.#.....#G#.....#...#
#.#.#.#.#####.#.#####.#.#.#
#.#.#...#...#.#...#.#.#.#.#
#.#.#####.#.#.###.#.#.#.#.#
#.#.......#.#.#...#.#.#.#.#
#.#########.#.#.###.#.###.#
#.........#.#.C.#...#...#.#
#########.#.#####.#.###h#.#
#...D.#...#.#...#.#.....#.#
#.#.#.#.###.#.###.#######.#
#.#.......#S#.........#...#
#########.#.#########.###.#
#.G.#...#....D......#....G#
#.#.#.#.###########.#####.#
P.#...#......GG.....#.....#
###########################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (0, 1) |
| `G` | glass | (13, 1) |
| `G` | glass | (14, 1) |
| `G` | glass | (2, 3) |
| `D` | door | (13, 3) |
| `G` | glass | (25, 3) |
| `S` | sanctuary | (11, 5) |
| `D` | door | (4, 7) |
| `h` | hollow | (23, 8) |
| `C` | crawler spawn | (14, 9) |
| `G` | glass | (15, 15) |
| `E` | exit | (1, 17) |
| `D` | door | (2, 17) |
| `G` | glass | (17, 17) |

## Route for the admin / مسیر پیشنهادی
The racks form a grid; use the pillars and boxes to break line of sight. The three doors are all on the route to the exit.

## Admin editing / ویرایش توسط ادمین
Edit `Level08_ColdStore.txt`. Keep the rack gaps at least one cell wide and the doors on the route.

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
