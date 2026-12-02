# II — the corridor

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level02_Corridor` |
| kind | story chapter |
| archetype | Rooms |
| grade | easy |
| grid | 27 × 18 (rasterized) |
| camera size | auto (room director) |
| lamps | 2 |
| threat | a crawler walks the corridor: slower than you, and it cannot open a door |
| map / build | `Assets/Data/Levels/Level02_Corridor.json` |

## Design intent / هدف طراحی
The first room with a creature, rebuilt as a grid level so it shares the loop, doors and reachability tests. It is a small loop with a sanctuary and one patrolling Crawler; the two doors are the first place the player has to choose whether to close a door behind them.

**فارسی:** اولین اتاقی که کراولر دارد. این اتاق حالا یک فایل ASCII است و همان loop، درها و تست‌های دسترسی بقیهٔ مراحل را دارد. یک sanctuary و یک کراولر گشت‌زن دارد؛ دو در جایی هستند که بازیکن باید تصمیم بگیرد در را ببندد یا نه.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level02_Corridor.json` (seed `2`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `F`, goal `I`.
- rooms: `A` passage 4×5, `B` passage 4×5, `F` entrance 5×5, `H` passage 5×4, `I` goal 5×6.
- corridors: `H`–`I` (door at I), `F`–`A` (door at F), `A`–`B`, `B`–`H`.
- content: crawler in `H` (beats H, H, H); sanctuary in `A`; hollow in `H`; box in `B`.

## Route for the admin / مسیر پیشنهادی
Start in the entrance room and follow the room chain; the goal room is behind a door. The sanctuary is the safe beat, the hollow is the cover, and the Crawler walks a clear line inside its own room rather than across a corridor.

## Admin editing / ویرایش توسط ادمین
1. Edit `Assets/Data/Levels/Level02_Corridor.json`, or change the seed/brief in `Tools/room_forge.py` and run `python3 Tools/room_forge.py`. Then run `python3 Tools/check_rooms.py`.
2. Keep the exit unreachable with the doors closed; the gated corridor is the lesson.
3. Keep the Crawler's three beats in one room so it never walks into a wall or a doorway.
4. Rebuild **Build Everything** (the scene is generated like every chapter).

## Tuning / تنظیم
- Crawler speed and hearing: `EchoTuningProfile` (`crawlerPatrolSpeedMultiplier`, `rho`, wall/door attenuation).
- Lamp budget: `LevelSceneKit.LampsFor`.
- Listen mode: `listenRadius`, `listenPulseInterval`, `listenRippleSeconds`.

## Acceptance / پذیرش
- [ ] `python3 Tools/check_rooms.py` passes for this chapter.
- [ ] Exit is unreachable with the doors closed and reachable when they are open.
- [ ] Every content room exists and every crawler beat stays inside its room.
- [ ] Scene builds; EditMode and PlayMode suites green.
