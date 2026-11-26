# IX — the floodgate

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level09_Floodgate` |
| kind | story chapter |
| archetype | Maze |
| grade | hard |
| grid | 29 × 19 |
| camera size | 6 |
| lamps | 3 |
| threat | a crawler, a glass floor, and one sanctuary on the far side of it |
| map / build | `Assets/Data/Levels/Level09_Floodgate.txt` |

## Design intent / هدف طراحی
A long glass floor with one sanctuary on the wrong side. The player has to cross it once and make the checkpoint count.

**فارسی:** کف شیشه‌ای طولانی و یک sanctuary در سمت دور. بازیکن باید یک بار عبور کند و checkpoint را ارزشمند کند. از روی شیشه ping نزن.

## Map / نقشه
```text
#############################
#.#...#...D....D..#.....#...#
#.#.#.#.#.#######.#.#.#.#.#.#
#.GG#...#.#.#.....#.#.#...#.#
#########.#.#.#######.#####.#
#.........#.#.G.......#.....#
#.#########.###.###.###.#####
#..G..#.......#.....#.#...#.#
#.###.###.###.#######.###.#.#
#.#.#...#.#...C.#.G.#.....#.#
#.#.###.#.#.#.#.#.#.#.#####.#
#...#...#.....#.#.#.#.#...#.#
#####.###.#####.#.#.#.#.#.#.#
#...#.#G..#.#.S.#.#.h.#.#...#
#.#G#.#.###.#.###.#####.###.#
#.#...#G#...#...#.#.....#...#
#.#.###.###.###.#.#####.#.###
#P#...........#.........#.DE#
#############################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (1, 1) |
| `D` | door | (26, 1) |
| `E` | exit | (27, 1) |
| `G` | glass | (7, 3) |
| `G` | glass | (3, 4) |
| `G` | glass | (7, 5) |
| `S` | sanctuary | (14, 5) |
| `h` | hollow | (20, 5) |
| `C` | crawler spawn | (14, 9) |
| `G` | glass | (18, 9) |
| `G` | glass | (3, 11) |
| `G` | glass | (14, 13) |
| `G` | glass | (2, 15) |
| `G` | glass | (3, 15) |
| `D` | door | (10, 17) |
| `D` | door | (15, 17) |

## Route for the admin / مسیر پیشنهادی
Reach the sanctuary on the far side of the glass, then take the doors to the exit. Do not ping from the glass.

## Admin editing / ویرایش توسط ادمین
Edit `Level09_Floodgate.txt`. The sanctuary is the room's promise; keep it reachable and past the glass.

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
