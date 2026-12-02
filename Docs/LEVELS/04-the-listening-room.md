# IV — the listening room

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level04_ListeningRoom` |
| kind | story chapter |
| archetype | Rooms |
| grade | medium |
| grid | 28 × 27 (rasterized) |
| camera size | auto (room director) |
| lamps | 2 |
| threat | a crawler patrols the main artery. doors hold it, hollows hide you |
| map / build | `Assets/Data/Levels/Level04_ListeningRoom.json` |

## Design intent / هدف طراحی
The first proper hunt: a crawler on the main artery, a hollow, and glass. The loop gives the player somewhere to run.

**فارسی:** اولین شکار جدی: کراولر در شریان اصلی، یک hollow و شیشه. حلقهٔ مسیر به بازیکن جای فرار می‌دهد. مسیر کراولر همان دنبالهٔ `c` است.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level04_ListeningRoom.json` (seed `4`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `I`, goal `M`.
- rooms: `A` passage 5×4, `B` passage 5×4, `F` hub 6×5, `H` hub 6×5, `I` entrance 5×5, `K` passage 5×4, `M` goal 6×5.
- corridors: `I`–`F` (door at I), `H`–`K`, `F`–`A`, `B`–`H`, `K`–`M` (door at M), `A`–`B`, `F`–`H`.
- content: crawler in `A` (beats A, A, A); sanctuary in `F`; glass in `K`; hollow in `A`; box in `H`.

## Route for the admin / مسیر پیشنهادی
Survey from the spawn, take the sanctuary, then use the hollow beside the artery. Cross only after the crawler passes; the exit door is on the far side.

## Admin editing / ویرایش توسط ادمین
Edit `Assets/Data/Levels/Level04_ListeningRoom.json`, or change the seed/brief in `Tools/room_forge.py` and run `python3 Tools/room_forge.py`. Then run `python3 Tools/check_rooms.py`.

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
