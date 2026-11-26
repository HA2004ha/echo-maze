# V — the sump stairs

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level05_SumpStairs` |
| kind | story chapter |
| archetype | Maze |
| grade | medium |
| grid | 23 × 15 |
| camera size | 6 |
| lamps | 2 |
| threat | a crawler, and more glass than you have silent steps for |
| map / build | `Assets/Data/Levels/Level05_SumpStairs.txt` |

## Design intent / هدف طراحی
Two doors and a floor of glass. The room asks the player to choose which door to spend and when to move quietly.

**فارسی:** دو در و کف شیشه‌ای. بازیکن باید انتخاب کند کدام در را باز کند و چه وقت بی‌صدا حرکت کند. هر دو در باید روی مسیر خروج باشند.

## Map / نقشه
```text
#######################
#....h......#.....#.DE#
###.#######.###.#G#.###
#S..#.....#.....#.#...#
#.#######.#######.#.###
#.......#...G.#...#.G.#
#.#####.#.#.###.#####.#
#.#.G.#.#C#...#...#...#
###.#.#.#####.###.#.#.#
#...#.#.#...#.......#D#
#.###.#.#.#.#.#######.#
#...#.#...#G#.#.....#.#
###.#.#####.#.#.###.#.#
P...#.......#.....#...#
#######################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (0, 1) |
| `G` | glass | (11, 3) |
| `D` | door | (21, 5) |
| `G` | glass | (4, 7) |
| `C` | crawler spawn | (9, 7) |
| `G` | glass | (12, 9) |
| `G` | glass | (20, 9) |
| `S` | sanctuary | (1, 11) |
| `G` | glass | (17, 12) |
| `h` | hollow | (5, 13) |
| `D` | door | (20, 13) |
| `E` | exit | (21, 13) |

## Route for the admin / مسیر پیشنهادی
Find the sanctuary first; the two doors are on the route to the exit. Use the hollow beside the glass to wait out the patrol.

## Admin editing / ویرایش توسط ادمین
Edit `Level05_SumpStairs.txt`. Both doors must gate the exit; a door the player can walk around is a map mistake.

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
