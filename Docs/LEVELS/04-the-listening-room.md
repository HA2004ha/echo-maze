# IV — the listening room

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level04_ListeningRoom` |
| kind | story chapter |
| archetype | Maze |
| grade | medium |
| grid | 21 × 15 |
| camera size | 6 |
| lamps | 2 |
| threat | a crawler patrols the main artery. doors hold it, hollows hide you |
| map / build | `Assets/Data/Levels/Level04_ListeningRoom.txt` |

## Design intent / هدف طراحی
The first proper hunt: a crawler on the main artery, a hollow, and glass. The loop gives the player somewhere to run.

**فارسی:** اولین شکار جدی: کراولر در شریان اصلی، یک hollow و شیشه. حلقهٔ مسیر به بازیکن جای فرار می‌دهد. مسیر کراولر همان دنبالهٔ `c` است.

## Map / نقشه
```text
#.###################
#.#...........#.....#
#.#.#####.#.#.#.#.#.#
#...#...#.#.#.#.#.#.#
#.###.#.#.#.#.###.#.#
#.....#...#.#.#...#.#
#####.#####.#S#.###.#
#...#.#.....#.#.C.#.#
#.#.###.#####.###.#.#
#.#.#...#.G.#.#...#.#
#G#.#.###.#.#.#.###.#
#.#.#...#.#.#.#.#...#
#G#.###.#.#.#.#.#.###
#P#.....#.#.....#hDE#
#####################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (1, 1) |
| `h` | hollow | (17, 1) |
| `D` | door | (18, 1) |
| `E` | exit | (19, 1) |
| `G` | glass | (1, 2) |
| `G` | glass | (1, 4) |
| `G` | glass | (10, 5) |
| `C` | crawler spawn | (16, 7) |
| `S` | sanctuary | (13, 8) |

## Route for the admin / مسیر پیشنهادی
Survey from the spawn, take the sanctuary, then use the hollow beside the artery. Cross only after the crawler passes; the exit door is on the far side.

## Admin editing / ویرایش توسط ادمین
Edit `Level04_ListeningRoom.txt`. The crawler patrol is the `c` sequence; keep it in the artery and do not put a waypoint inside a hollow.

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
