# II — the corridor

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level02_Corridor` |
| kind | story chapter |
| archetype | Maze |
| grade | easy |
| grid | 21 × 13 |
| camera size | 6 |
| lamps | 2 |
| threat | a crawler walks the corridor: slower than you, and it cannot open a door |
| map / build | `Assets/Data/Levels/Level02_Corridor.txt` |

## Design intent / هدف طراحی
The first room with a creature, rebuilt as a grid level so it shares the loop, doors and reachability tests. It is a small loop with a sanctuary and one patrolling Crawler; the two doors are the first place the player has to choose whether to close a door behind them.

**فارسی:** اولین اتاقی که کراولر دارد. این اتاق حالا یک فایل ASCII است و همان loop، درها و تست‌های دسترسی بقیهٔ مراحل را دارد. یک sanctuary و یک کراولر گشت‌زن دارد؛ دو در جایی هستند که بازیکن باید تصمیم بگیرد در را ببندد یا نه.

## Map / نقشه
```text
#####################
#ED...#.....#.......#
###.#.#.###.#S###.#.#
#.....#.#.#.#.#...#.#
#.#####D#.#.#.#c###.#
#.....#...#...#.#...#
#####.###.#####C#.###
#.h.#.......#..c#G..#
#.#.#########.###.#.#
#.#G..#.....G.#G..#.#
#.#.#.#.#######.###.#
#.#.....#..........N#
#P###################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (1, 0) |
| `N` | noise zone | (19, 1) |
| `G` | glass | (3, 3) |
| `G` | glass | (12, 3) |
| `G` | glass | (15, 3) |
| `h` | hollow | (2, 5) |
| `c` | crawler waypoint | (15, 5) |
| `G` | glass | (17, 5) |
| `C` | crawler spawn | (15, 6) |
| `D` | door | (7, 8) |
| `c` | crawler waypoint | (15, 8) |
| `S` | sanctuary | (13, 10) |
| `E` | exit | (1, 11) |
| `D` | door | (2, 11) |

## Route for the admin / مسیر پیشنهادی
Spawn is bottom-left; the exit is top-left behind the two doors. Follow the loop, take the sanctuary on the right-hand artery, and cross the glass only when the Crawler has passed. The `N` cell is a noise zone: hearing through it is attenuated and Listen mode is masked.

## Admin editing / ویرایش توسط ادمین
1. Edit `Level02_Corridor.txt`.
2. Keep the exit unreachable with both doors closed; the two `D` cells are the lesson.
3. Keep `C`/`c` on the loop so the patrol never walks into a wall.
4. Rebuild **Build Everything** (the scene is generated like every chapter).

## Tuning / تنظیم
- Crawler speed and hearing: `EchoTuningProfile` (`crawlerPatrolSpeedMultiplier`, `rho`, wall/door attenuation).
- Lamp budget: `LevelSceneKit.LampsFor`.
- Listen mode: `listenRadius`, `listenPulseInterval`, `listenRippleSeconds`.

## Acceptance / پذیرش
- [ ] Map parses, one `P` and one `E`.
- [ ] Exit is unreachable with the doors closed and reachable when they are open.
- [ ] Every `C`, `c`, `S`, `G`, `h`, `N` is reachable.
- [ ] Scene builds; EditMode and PlayMode suites green.
