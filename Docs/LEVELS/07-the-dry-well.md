# VII — the dry well

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level07_DryWell` |
| kind | story chapter |
| archetype | Maze |
| grade | hard |
| grid | 25 × 17 |
| camera size | 6 |
| lamps | 3 |
| threat | a crawler, and hollows that only hide a quiet step |
| map / build | `Assets/Data/Levels/Level07_DryWell.txt` |

## Design intent / هدف طراحی
The first hard room. Its two hollows are close enough to be tempting, but a loud ping inside one breaks cover.

**فارسی:** اولین اتاق سخت. دو hollow آن نزدیک و وسوسه‌انگیز هستند، اما ping بلند داخل hollow پوشش را می‌شکند. مسیر خروج در انتهای چاه است.

## Map / نقشه
```text
#########################
#ED.........#...#.......#
#######.#####.#.#.###.#.#
#.....#.......#...#...#.#
###.#####G#########.###.#
#.#.#...#.....#...#.#...#
#.#.#.#.#####.#.#.#.#.###
#...#h#..G#....G#.#.#...#
#.###C###.#.#.#####.###D#
#.#...#...#...#...S.#...#
#.#.###.#######.#####.###
#.....#h........#...#...#
###.#.#############.###.#
#...#...#.....#.....#...#
#.###.#.#.#.###.#.###.###
#P#....G..#.....#.......#
#########################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (1, 1) |
| `G` | glass | (7, 1) |
| `h` | hollow | (7, 5) |
| `S` | sanctuary | (18, 7) |
| `C` | crawler spawn | (5, 8) |
| `D` | door | (23, 8) |
| `h` | hollow | (5, 9) |
| `G` | glass | (9, 9) |
| `G` | glass | (15, 9) |
| `G` | glass | (9, 12) |
| `E` | exit | (1, 15) |
| `D` | door | (2, 15) |

## Route for the admin / مسیر پیشنهادی
Find the hollows before the crawler finds you. The exit door is at the far end; cross the open well only after a patrol passes.

## Admin editing / ویرایش توسط ادمین
Edit `Level07_DryWell.txt`. A hollow that is too safe makes the room trivial; keep it near the patrol route.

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
