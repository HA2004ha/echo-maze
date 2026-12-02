# X — the sump

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level10_Sump` |
| kind | story chapter |
| archetype | Rooms |
| grade | brutal |
| grid | 37 × 28 (rasterized) |
| camera size | auto (room director) |
| lamps | 3 |
| threat | a crawler in the sump, one sanctuary, and the longest walk in the game |
| map / build | `Assets/Data/Levels/Level10_Sump.json` |

## Design intent / هدف طراحی
The last story room. The longest walk, the most doors, and the final light that is not a lantern.

**فارسی:** آخرین اتاق داستان: طولانی‌ترین مسیر، بیشترین درها و نوری که فانوس نیست. sanctuary را حذف نکن و میان‌بر به خروج اضافه نکن.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level10_Sump.json` (seed `10`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `Q`, goal `A`.
- rooms: `A` goal 5×6, `B` passage 5×4, `F` hub 6×5, `H` alcove 4×4, `I` passage 4×5, `K` passage 4×4, `M` hub 6×6, `O` passage 4×5, `Q` entrance 5×5, `T` hub 6×5, `U` hub 5×6, `W` passage 5×5.
- corridors: `Q`–`I` (door at Q), `K`–`T` (door at K), `O`–`M`, `B`–`A` (locked door at A), `W`–`O`, `I`–`K`, `M`–`F`, `F`–`H`, `T`–`U` (door at T), `F`–`B`, `U`–`W`, `U`–`M`, `Q`–`T`.
- content: crawler in `I` (beats I, I, I); sanctuary in `T`; sanctuary in `F`; valve in `T`; glass in `B`; glass in `I`; noise in `K`; hollow in `O`; box in `M`; box in `U`.

## Route for the admin / مسیر پیشنهادی
Find the sanctuary in the middle of the descent. The three doors are on the route to the exit; the last stretch is open floor and a crawler.

## Admin editing / ویرایش توسط ادمین
Edit `Assets/Data/Levels/Level10_Sump.json`, or change the seed/brief in `Tools/room_forge.py` and run `python3 Tools/room_forge.py`. Then run `python3 Tools/check_rooms.py`.

1. Edit the map or scene builder named above.
2. Keep the exit unreachable with its door closed; the gate is a real lock, not decoration.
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
- [ ] `python3 Tools/check_rooms.py` passes for this chapter.
- [ ] The exit is unreachable with every door closed (for a gated room).
- [ ] Every content room exists and every crawler beat stays inside its room.
- [ ] The room has a loop, a hiding option, and a door or a hollow within about 20–30 seconds of travel.
- [ ] The scene builds and the EditMode suite is green.
- [ ] کپچر نهایی از بازیکن گرفته شده و مسیر بدون راهنما قابل انجام است.
