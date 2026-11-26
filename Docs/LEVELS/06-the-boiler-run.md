# VI — the boiler run

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level06_BoilerRun` |
| kind | story chapter |
| archetype | Maze |
| grade | medium |
| grid | 25 × 17 |
| camera size | 6 |
| lamps | 2 |
| threat | a crawler on a long patrol, and a glass run on the way out |
| map / build | `Assets/Data/Levels/Level06_BoilerRun.txt` |

## Design intent / هدف طراحی
A long patrol on a long room. The player has to learn the timing instead of reacting to a nearby creature.

**فارسی:** گشت طولانی در اتاق طولانی. بازیکن باید زمان‌بندی را یاد بگیرد، نه اینکه فقط به دشمن نزدیک واکنش بدهد. دو sanctuary دو نیمهٔ مسیر را می‌سازند.

## Map / نقشه
```text
#########################
#.....#...#.#.......G.DE#
#.#.#.#.#.#.#.###.#######
#.#.#...#h#.....#..G#...#
###.#####.#####.###.#.#.#
#S..#..S#.......#..G#.#.#
#.#.#.#.#######.#.###.#G#
#.#G#.#...#...D.#.#...#.#
#C###.###.#.#####.#.###.#
#.....#.#.#..G#...#.....#
#.#####.#.###.#.#######.#
#G......#...#.#...#.....#
#.#########.#.###.#.#####
#.#...#.....#.....#.#...#
###.#.#.#.#########.#G#.#
#P..#...#.............#.#
#########################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (1, 1) |
| `G` | glass | (21, 2) |
| `G` | glass | (1, 5) |
| `G` | glass | (13, 7) |
| `C` | crawler spawn | (1, 8) |
| `G` | glass | (3, 9) |
| `D` | door | (14, 9) |
| `G` | glass | (23, 10) |
| `S` | sanctuary | (1, 11) |
| `S` | sanctuary | (7, 11) |
| `G` | glass | (19, 11) |
| `h` | hollow | (9, 13) |
| `G` | glass | (19, 13) |
| `G` | glass | (20, 15) |
| `D` | door | (22, 15) |
| `E` | exit | (23, 15) |

## Route for the admin / مسیر پیشنهادی
Use the two sanctuaries as the two halves of the run. The glass run is before the exit; Shift through it after the crawler turns.

## Admin editing / ویرایش توسط ادمین
Edit `Level06_BoilerRun.txt`. Keep the patrol long and the two sanctuaries on opposite sides of the room.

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
