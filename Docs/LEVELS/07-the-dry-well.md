# VII — the dry well

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level07_DryWell` |
| kind | story chapter |
| archetype | Rooms |
| grade | hard |
| grid | 37 × 17 (rasterized) |
| camera size | auto (room director) |
| lamps | 3 |
| threat | a crawler, and hollows that only hide a quiet step |
| map / build | `Assets/Data/Levels/Level07_DryWell.json` |

## Design intent / هدف طراحی
The first hard room. Its two hollows are close enough to be tempting, but a loud ping inside one breaks cover.

**فارسی:** اولین اتاق سخت. دو hollow آن نزدیک و وسوسه‌انگیز هستند، اما ping بلند داخل hollow پوشش را می‌شکند. مسیر خروج در انتهای چاه است.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level07_DryWell.json` (seed `7`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `I`, goal `M`.
- rooms: `A` passage 5×5, `B` hub 6×6, `F` passage 4×5, `H` passage 5×5, `I` entrance 5×5, `K` passage 4×4, `M` goal 5×5, `O` passage 4×5.
- corridors: `O`–`M` (door at M), `B`–`A`, `H`–`O` (door at O), `I`–`K` (door at I), `B`–`F`, `F`–`H`, `K`–`B`, `I`–`A`.
- content: crawler in `K` (beats K, K, K); sanctuary in `B`; glass in `H`; hollow in `K`; hollow in `F`; box in `A`.

## Route for the admin / مسیر پیشنهادی
Find the hollows before the crawler finds you. The exit door is at the far end; cross the open well only after a patrol passes.

## Admin editing / ویرایش توسط ادمین
Edit `Assets/Data/Levels/Level07_DryWell.json`, or change the seed/brief in `Tools/room_forge.py` and run `python3 Tools/room_forge.py`. Then run `python3 Tools/check_rooms.py`.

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
