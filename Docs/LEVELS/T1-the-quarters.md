# I — the quarters

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Trial01_Quarters` |
| kind | trial |
| archetype | Rooms |
| grade | hard |
| grid | 31 × 9 |
| camera size | 5.5 |
| lamps | 3 |
| threat | a crawler among the stores, and doors that make the rooms a route |
| map / build | `Assets/Data/Levels/Trial01_Quarters.txt` |

## Design intent / هدف طراحی
The room-by-room trial. Five named chambers share walls and doors; the camera frames one room at a time. The valve in J opens the locked door L into K.

**فارسی:** حالت اتاق‌به‌اتاق: هر حرف بزرگ یک اتاق است و دوربین همان اتاق را قاب می‌گیرد. شیر `V` در اتاق J در قفل‌شدهٔ `L` را باز می‌کند. حرف هر اتاق باید یکتا باشد و از حروف رزرو‌شده استفاده نشود.

## Map / نقشه
```text
###############################
#.....#.....#.....#.....#.....#
#h..S.#.....#.H...#.....#.....#
#.....#.GG..#.c.c.#..V..#.....#
#.A...D.....D.....D.....L...E.#
#.....#.....#.....#.....#.....#
#.P...#..oB.#.cCc.#Jb...#..K..#
#.....#.....#.....#.....#.....#
###############################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (2, 2) |
| `o` | pillar | (9, 2) |
| `c` | crawler waypoint | (14, 2) |
| `C` | crawler spawn | (15, 2) |
| `c` | crawler waypoint | (16, 2) |
| `b` | box | (20, 2) |
| `D` | door | (6, 4) |
| `D` | door | (12, 4) |
| `D` | door | (18, 4) |
| `L` | locked door | (24, 4) |
| `E` | exit | (28, 4) |
| `G` | glass | (8, 5) |
| `G` | glass | (9, 5) |
| `c` | crawler waypoint | (14, 5) |
| `c` | crawler waypoint | (16, 5) |
| `V` | valve | (21, 5) |
| `h` | hollow | (1, 6) |
| `S` | sanctuary | (4, 6) |

## Route for the admin / مسیر پیشنهادی
A → door → B (glass) → door → H (crawler) → door → J (valve) → L (locked) → K (exit). The valve is loud; turn it only after you know where the crawler is.

## Admin editing / ویرایش توسط ادمین
Each capital letter is a room seed; `D` is an ordinary door, `L` a locked door, `V` the valve. The room letter must be unique and not one of the reserved markers (C, D, E, G, L, P, R, S, V, Z). Keep one `L` between the valve and the exit.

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
