# III — the bell room

## At a glance / نگاه کوتاه
| Field | Value |
|---|---|
| scene | `Trial03_BellRoom` |
| kind | trial |
| archetype | Resonance |
| grade | medium |
| grid | 17 × 13 |
| camera size | 6 |
| lamps | 2 |
| threat | nothing hunts here. the room listens instead |
| map / build | `Assets/Data/Levels/Trial03_BellRoom.txt` |

## Design intent / هدف طراحی
The resonance trial. Three `R` plates answer three kinds of sound: a shout (0.55), the F pulse (full circle), and any echo above 0.15. All three open the locked door L.

**فارسی:** حالت پازل صوتی: سه صفحهٔ `R` هرکدام به یک نوع صدا پاسخ می‌دهند (فریاد، پالس F، هر پژواک). هر سه صفحه درِ `L` را باز می‌کنند. صفحهٔ F باید از نزدیک لمس شود.

## Map / نقشه
```text
#################
#.......E.......#
########L########
#...............#
#.o...........b.#
#.......R.......#
#...............#
#...............#
#...R.......R...#
#...............#
#h..............#
#.......P.......#
#################
```

**Markers / نشانه‌ها**

| marker | meaning | cell (x, y from bottom-left) |
|---|---|---|
| `P` | player spawn | (8, 1) |
| `h` | hollow | (1, 2) |
| `R` | resonance plate | (4, 4) |
| `R` | resonance plate | (12, 4) |
| `R` | resonance plate | (8, 7) |
| `o` | pillar | (2, 8) |
| `b` | box | (14, 8) |
| `L` | locked door | (8, 10) |
| `E` | exit | (8, 11) |

## Route for the admin / مسیر پیشنهادی
Stand near each plate and use the sound it asks for. The F plate must be reached on foot: its radius is short. The exit is behind L.

## Admin editing / ویرایش توسط ادمین
`R` cells are plates, in map order: first shout, second F pulse, third any echo. The plate does not need a collider; the line cast checks that no wall is between the ping origin and the plate.

1. Edit the map or scene builder named above.
2. Keep `P` and `E` on floor, and make the exit unreachable while its door is closed.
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
- [ ] The map parses and `P`/`E` exist.
- [ ] The exit is unreachable with every door closed (for a gated room).
- [ ] Every `C`, `c`, `h`, `S`, `G`, `R`, `Z`, `V` is on reachable floor.
- [ ] The room has a loop, a hiding option, and a door or a hollow within about 20–30 seconds of travel.
- [ ] The scene builds and the EditMode suite is green.
- [ ] کپچر نهایی از بازیکن گرفته شده و مسیر بدون راهنما قابل انجام است.
