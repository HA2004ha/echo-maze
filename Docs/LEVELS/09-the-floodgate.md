# IX — the floodgate

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level09_Floodgate` |
| kind | story chapter |
| archetype | Rooms |
| grade | hard |
| grid | 38 × 28 (rasterized) |
| camera size | auto (room director) |
| lamps | 3 |
| threat | a crawler, a glass floor, and one sanctuary on the far side of it |
| map / build | `Assets/Data/Levels/Level09_Floodgate.json` |

## Design intent / هدف طراحی
A long glass floor with one sanctuary on the wrong side. The player has to cross it once and make the checkpoint count.

**فارسی:** کف شیشه‌ای طولانی و یک sanctuary در سمت دور. بازیکن باید یک بار عبور کند و checkpoint را ارزشمند کند. از روی شیشه ping نزن.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level09_Floodgate.json` (seed `9`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `M`, goal `T`.
- rooms: `A` passage 4×4, `B` hub 5×6, `F` passage 4×5, `H` passage 5×5, `I` hub 6×6, `K` hub 6×5, `M` entrance 5×5, `O` hub 6×6, `Q` passage 5×4, `T` goal 6×5.
- corridors: `M`–`O` (door at M), `Q`–`I`, `F`–`K`, `A`–`H` (door at A), `I`–`B`, `B`–`F` (door at B), `O`–`Q`, `B`–`A`, `K`–`T` (locked door at T), `O`–`H`, `I`–`K`.
- content: crawler in `I` (beats I, I, I); sanctuary in `O`; valve in `O`; glass in `Q`; glass in `I`; noise in `K`; hollow in `A`; box in `B`.

## Route for the admin / مسیر پیشنهادی
Reach the sanctuary on the far side of the glass, then take the doors to the exit. Do not ping from the glass.

## Admin editing / ویرایش توسط ادمین
Edit `Assets/Data/Levels/Level09_Floodgate.json`, or change the seed/brief in `Tools/room_forge.py` and run `python3 Tools/room_forge.py`. Then run `python3 Tools/check_rooms.py`.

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
