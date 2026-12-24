# Front / back walk sheet frame order

The two delivered sheets in the project root (`front-walking-sheet.png`, `back-walking-sheet.png`) each
hold six shuffled frames. They were re-cut into play order into:

- `Assets/Art/Sprites/Player/WalkFront/Frame_0.png` … `Frame_5.png`
- `Assets/Art/Sprites/Player/WalkBack/Frame_0.png` … `Frame_5.png`

The ordered contact sheets are `front-walk-order.png` and `back-walk-order.png` in this folder.
`extract_walk_frames.py` reproduces the cut from the root sheets.

## Confirmed order

Both cycles are a full two-step stride with the same structure:

`contact right → pass → swing left → contact left → pass → swing right`

| Output frame | Front sheet column | Back sheet column | Role |
|---|---|---|---|
| Frame_0 | col 2 | col 3 | contact right foot (smooth light forward foot) |
| Frame_1 | col 0 | col 1 | pass / weight over the planted right foot |
| Frame_2 | col 3 | col 2 | swing left foot (creased/lifted highlight) |
| Frame_3 | col 5 | col 5 | contact left foot (smooth light forward foot) |
| Frame_4 | col 4 | col 0 | pass / weight shift |
| Frame_5 | col 1 | col 4 | swing right foot (creased/lifted highlight) |

Frames 0–2 play on the first footstep of the stride and frames 3–5 on the second; `PlayerVisual`
toggles the half whenever the footstep clock wraps, so each foot steps once per cycle.

## Cut settings

- Sheet frame extraction: solid alpha bbox (`alpha > 60`), torso/figure bbox centred on a `256 × 256`
  transparent canvas (no baked vertical offset; the runtime hop supplies the bob).
- Import: Single sprite, centre pivot `(0.5, 0.5)`, PPU `230`, trilinear filter, mipmaps on, max size
  `1024` (no-op at 256).
- Drawn silhouette at this PPU is about `0.99` world units tall and `0.89` wide, matching the front
  and back stills.
