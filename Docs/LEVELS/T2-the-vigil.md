# II — the vigil

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Trial02_Vigil` |
| kind | trial |
| archetype | Holdout |
| grade | brutal |
| grid | 21 × 15 |
| camera size | 7 |
| lamps | 3 |
| threat | two crawlers in the open, and nowhere to hide but the light you brought |
| map / build | `Assets/Data/Levels/Trial02_Vigil.txt` |

## Design intent / هدف طراحی
The holdout trial. The `Z` cells are a ring; the clock only runs while the player is inside it. After 60 seconds the locked door L opens.

**فارسی:** حالت مقاومت: سلول‌های `Z` حلقهٔ نگه‌داشتن هستند و تایمر فقط وقتی بازیکن داخل حلقه است کار می‌کند. بعد از ۶۰ ثانیه درِ قفل `L` باز می‌شود. این مرحله sanctuary ندارد.

## Map / نقشه
```text
#####################
#.........E.........#
##########L##########
#...................#
#.h.......c.......h.#
#..c....ZZZZZ....c..#
#.......ZZZZZ.......#
#.....o.ZZZZZ.b.....#
#.......ZZZZZ.......#
#.......ZZZZZ.......#
#...................#
#..c.............c..#
#...................#
#.........P.........#
#####################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (10, 1) |
| `c` | crawler waypoint | (3, 3) |
| `c` | crawler waypoint | (17, 3) |
| `Z` | holdout ring | (8, 5) |
| `Z` | holdout ring | (9, 5) |
| `Z` | holdout ring | (10, 5) |
| `Z` | holdout ring | (11, 5) |
| `Z` | holdout ring | (12, 5) |
| `Z` | holdout ring | (8, 6) |
| `Z` | holdout ring | (9, 6) |
| `Z` | holdout ring | (10, 6) |
| `Z` | holdout ring | (11, 6) |
| `Z` | holdout ring | (12, 6) |
| `o` | pillar | (6, 7) |
| `Z` | holdout ring | (8, 7) |
| `Z` | holdout ring | (9, 7) |
| `Z` | holdout ring | (10, 7) |
| `Z` | holdout ring | (11, 7) |
| `Z` | holdout ring | (12, 7) |
| `b` | box | (14, 7) |
| `Z` | holdout ring | (8, 8) |
| `Z` | holdout ring | (9, 8) |
| `Z` | holdout ring | (10, 8) |
| `Z` | holdout ring | (11, 8) |
| `Z` | holdout ring | (12, 8) |
| `c` | crawler waypoint | (3, 9) |
| `Z` | holdout ring | (8, 9) |
| `Z` | holdout ring | (9, 9) |
| `Z` | holdout ring | (10, 9) |
| `Z` | holdout ring | (11, 9) |
| `Z` | holdout ring | (12, 9) |
| `c` | crawler waypoint | (17, 9) |
| `h` | hollow | (2, 10) |
| `c` | crawler waypoint | (10, 10) |
| `h` | hollow | (18, 10) |
| `L` | locked door | (10, 12) |
| `E` | exit | (10, 13) |

## Route for the admin / مسیر پیشنهادی
Enter the ring in the centre, survive with two crawlers on the shared patrol, and step out only when the count reaches zero. The exit is behind L.

## Admin editing / ویرایش توسط ادمین
`Z` cells define the ring; `L` gates the exit; `C`/`c` define the crawlers. Change the duration in `ChapterStory` (`goalSeconds`) and the ring in the map. There is no sanctuary on purpose.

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
