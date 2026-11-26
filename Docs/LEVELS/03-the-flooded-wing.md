# III — the flooded wing

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level03_FloodedWing` |
| kind | story chapter |
| archetype | Maze |
| grade | easy |
| grid | 21 × 13 |
| camera size | 6 |
| lamps | 2 |
| threat | nothing hunts here yet. the glass under the water announces you |
| map / build | `Assets/Data/Levels/Level03_FloodedWing.txt` |

## Design intent / هدف طراحی
A quiet chapter after the first crawler. It teaches that a noisy floor can be the enemy: the glass under the water reports every normal step.

**فارسی:** این فصل دشمن ندارد و درسش کف شیشه‌ای است. شیشه باید روی مسیر باشد تا بازیکن مجبور شود Shift را انتخاب کند.

## Map / نقشه
```text
###################.#
#E#.....#.#.........#
#D#G#.#.#.#.#.#######
#...#.#...#.#.......#
#####.#G###.#######.#
#.....#.#...#.....#G#
#.#######.#####.#.#.#
#.........#.....#.#.#
#.#######h###S###.#.#
#.#.....#.....#...#.#
###.###.#######.#.#.#
#...#......G....#...#
#P###################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (1, 0) |
| `G` | glass | (11, 1) |
| `h` | hollow | (9, 4) |
| `S` | sanctuary | (13, 4) |
| `G` | glass | (19, 7) |
| `G` | glass | (7, 8) |
| `D` | door | (1, 10) |
| `G` | glass | (3, 10) |
| `E` | exit | (1, 11) |

## Route for the admin / مسیر پیشنهادی
Follow the water line to the sanctuary, cross the glass patch only on Shift, and take the door to the exit. There is no crawler, so the lesson is the floor.

## Admin editing / ویرایش توسط ادمین
The map is `Level03_FloodedWing.txt`. Keep the glass patch on the route, not beside it, and keep every marker on reachable floor.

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
