# VIII — the cold store

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level08_ColdStore` |
| kind | story chapter |
| archetype | Rooms |
| grade | hard |
| grid | 27 × 27 (rasterized) |
| camera size | auto (room director) |
| lamps | 3 |
| threat | a crawler among racks where nothing echoes twice the same way |
| map / build | `Assets/Data/Levels/Level08_ColdStore.json` |

## Design intent / هدف طراحی
Three doors and a rack maze. The player must decide which doors to open and which to leave closed as a barrier.

**فارسی:** سه در و یک انبار قفسه‌ای. بازیکن باید تصمیم بگیرد کدام درها را باز کند و کدام را به عنوان سد ببندد. شکاف قفسه‌ها باید حداقل یک سلول باشد.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level08_ColdStore.json` (seed `8`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `M`, goal `O`.
- rooms: `A` passage 4×5, `B` hub 6×5, `F` passage 4×5, `H` hub 6×5, `I` hub 6×5, `K` hub 5×6, `M` entrance 5×5, `O` goal 6×5, `Q` passage 4×5.
- corridors: `M`–`H` (door at M), `Q`–`O` (locked door at O), `F`–`K`, `B`–`A` (door at B), `H`–`I`, `B`–`F`, `K`–`Q`, `I`–`B`, `I`–`K`, `A`–`H`.
- content: crawler in `A` (beats A, A, A); sanctuary in `H`; valve in `H`; glass in `Q`; box in `B`; box in `I`; box in `K`.

## Route for the admin / مسیر پیشنهادی
The racks form a grid; use the pillars and boxes to break line of sight. The three doors are all on the route to the exit.

## Admin editing / ویرایش توسط ادمین
Edit `Assets/Data/Levels/Level08_ColdStore.json`, or change the seed/brief in `Tools/room_forge.py` and run `python3 Tools/room_forge.py`. Then run `python3 Tools/check_rooms.py`.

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
