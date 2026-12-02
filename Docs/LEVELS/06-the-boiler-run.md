# VI — the boiler run

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Level06_BoilerRun` |
| kind | story chapter |
| archetype | Rooms |
| grade | medium |
| grid | 37 × 17 (rasterized) |
| camera size | auto (room director) |
| lamps | 2 |
| threat | a crawler on a long patrol, and a glass run on the way out |
| map / build | `Assets/Data/Levels/Level06_BoilerRun.json` |

## Design intent / هدف طراحی
A long patrol on a long room. The player has to learn the timing instead of reacting to a nearby creature.

**فارسی:** گشت طولانی در اتاق طولانی. بازیکن باید زمان‌بندی را یاد بگیرد، نه اینکه فقط به دشمن نزدیک واکنش بدهد. دو sanctuary دو نیمهٔ مسیر را می‌سازند.

## Map / نقشه

The level is a room graph in `Assets/Data/Levels/Level06_BoilerRun.json` (seed `6`). `Tools/room_forge.py` generates it and `RoomRasterizer` turns it into the grid the game builds; open **Tools ▸ Echo Maze ▸ Level Studio** for the current preview.

- start `I`, goal `F`.
- rooms: `A` passage 4×4, `B` passage 4×5, `F` goal 5×6, `H` passage 5×5, `I` entrance 5×5, `K` hub 6×5, `M` passage 5×4, `O` passage 5×5.
- corridors: `K`–`M`, `I`–`A` (door at I), `M`–`O`, `B`–`K`, `H`–`F` (locked door at F), `O`–`H`, `A`–`B`, `I`–`K` (door at K).
- content: crawler in `B` (beats B, B, B); sanctuary in `K`; valve in `K`; glass in `O`; noise in `B`; noise in `M`; box in `A`.

## Route for the admin / مسیر پیشنهادی
Use the two sanctuaries as the two halves of the run. The glass run is before the exit; Shift through it after the crawler turns.

## Admin editing / ویرایش توسط ادمین
Edit `Assets/Data/Levels/Level06_BoilerRun.json`, or change the seed/brief in `Tools/room_forge.py` and run `python3 Tools/room_forge.py`. Then run `python3 Tools/check_rooms.py`.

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
