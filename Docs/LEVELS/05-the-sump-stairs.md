# V — the sump stairs

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level05_SumpStairs` |
| kind | story chapter |
| archetype | Rooms |
| grade | medium |
| grid | 27 × 27 (rasterized) |
| camera size | auto (room director) |
| lamps | 2 |
| threat | a crawler, and more glass than you have silent steps for |
| map / build | `Assets/Data/Levels/Level05_SumpStairs.json` |

## Design intent / هدف طراحی
Two doors and a floor of glass. The room asks the player to choose which door to spend and when to move quietly.

**فارسی:** دو در و کف شیشه‌ای. بازیکن باید انتخاب کند کدام در را باز کند و چه وقت بی‌صدا حرکت کند. هر دو در باید روی مسیر خروج باشند.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level05_SumpStairs.json` (seed `5`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `I`, goal `A`.
- rooms: `A` goal 5×6, `B` passage 4×4, `F` passage 4×5, `H` passage 5×4, `I` entrance 5×5, `K` passage 4×4, `M` passage 4×5.
- corridors: `I`–`K` (door at I), `M`–`H`, `B`–`A` (door at A), `H`–`F`, `K`–`M`, `F`–`B` (door at B).
- content: crawler in `F` (beats F, F, F); sanctuary in `B`; glass in `M`; glass in `H`; glass in `F`; box in `K`.

## Route for the admin / مسیر پیشنهادی
Find the sanctuary first; the two doors are on the route to the exit. Use the hollow beside the glass to wait out the patrol.

## Admin editing / ویرایش توسط ادمین
Edit `Assets/Data/Levels/Level05_SumpStairs.json`, or change the seed/brief in `Tools/room_forge.py` and run `python3 Tools/room_forge.py`. Then run `python3 Tools/check_rooms.py`.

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
