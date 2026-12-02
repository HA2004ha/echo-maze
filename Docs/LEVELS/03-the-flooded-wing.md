# III — the flooded wing

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level03_FloodedWing` |
| kind | story chapter |
| archetype | Rooms |
| grade | easy |
| grid | 26 × 18 (rasterized) |
| camera size | auto (room director) |
| lamps | 2 |
| threat | nothing hunts here yet. the glass under the water announces you |
| map / build | `Assets/Data/Levels/Level03_FloodedWing.json` |

## Design intent / هدف طراحی
A quiet chapter after the first crawler. It teaches that a noisy floor can be the enemy: the glass under the water reports every normal step.

**فارسی:** این فصل دشمن ندارد و درسش کف شیشه‌ای است. شیشه باید روی مسیر باشد تا بازیکن مجبور شود Shift را انتخاب کند.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level03_FloodedWing.json` (seed `3`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `H`, goal `I`.
- rooms: `A` passage 4×4, `B` passage 4×4, `F` passage 4×5, `H` entrance 5×5, `I` goal 5×6, `K` passage 4×5.
- corridors: `F`–`K`, `H`–`A` (door at H), `A`–`B`, `K`–`I` (door at I), `B`–`F`.
- content: sanctuary in `A`; glass in `F`; glass in `K`; box in `B`.

## Route for the admin / مسیر پیشنهادی
Follow the water line to the sanctuary, cross the glass patch only on Shift, and take the door to the exit. There is no crawler, so the lesson is the floor.

## Admin editing / ویرایش توسط ادمین
The map is generated from `Assets/Data/Levels/Level03_FloodedWing.json`. Keep the glass patch on the route, not beside it, and keep every content room reachable.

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
