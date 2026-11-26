# X — the sump

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level10_Sump` |
| kind | story chapter |
| archetype | Maze |
| grade | brutal |
| grid | 31 × 21 |
| camera size | 6 |
| lamps | 3 |
| threat | a crawler in the sump, one sanctuary, and the longest walk in the game |
| map / build | `Assets/Data/Levels/Level10_Sump.txt` |

## Design intent / هدف طراحی
The last story room. The longest walk, the most doors, and the final light that is not a lantern.

**فارسی:** آخرین اتاق داستان: طولانی‌ترین مسیر، بیشترین درها و نوری که فانوس نیست. sanctuary را حذف نکن و میان‌بر به خروج اضافه نکن.

## Map / نقشه
```text
#############.#################
#E#.........#...............#.#
#D#.#####.#.#####.#.###.###.#.#
#.#.#.....#.......#G..#.#...#.#
#.#.#.###############.#.#.#.#.#
#...#.#.......#.....#.#...#...#
#G###.#.#####.#.###.#.###.###.#
#.#...#.#...#.#.#...#...#.#...#
#.#.#####.#G#.#.#.#####.#.#.###
#.#.......#.#.#.#.....#...#.D.#
#h#######.#.#.#.#####.#######C#
#...#...#.#.#...#...#...#.....#
#.###.#.###.#.#####.###.#.#####
#.#...#.....#.......#...#...#h#
#.#.###############.#.#####.#.#
#...G.S...#.......#.#....D..#.#
#####.###.#.#######.#########.#
#...#..G#.#...#...#.#.......#.#
#.#.#####.#.#.#.#.#.###.###.#.#
#P#...G...#.....#.......#.....#
###############################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (1, 1) |
| `G` | glass | (6, 1) |
| `G` | glass | (7, 3) |
| `G` | glass | (4, 5) |
| `S` | sanctuary | (6, 5) |
| `D` | door | (25, 5) |
| `h` | hollow | (29, 7) |
| `h` | hollow | (1, 10) |
| `C` | crawler spawn | (29, 10) |
| `D` | door | (28, 11) |
| `G` | glass | (11, 12) |
| `G` | glass | (1, 14) |
| `G` | glass | (19, 17) |
| `D` | door | (1, 18) |
| `E` | exit | (1, 19) |

## Route for the admin / مسیر پیشنهادی
Find the sanctuary in the middle of the descent. The three doors are on the route to the exit; the last stretch is open floor and a crawler.

## Admin editing / ویرایش توسط ادمین
Edit `Level10_Sump.txt`. This is the final room: do not add a shortcut to the exit and do not remove the single sanctuary.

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
