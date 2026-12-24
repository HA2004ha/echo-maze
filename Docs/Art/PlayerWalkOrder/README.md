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


# 3/4 (diagonal) front / back walk sheet frame order

The two delivered 3/4 sheets in the project root (`34-front-walking-sheet.jpeg`,
`34-back-walking-sheet.png`) each hold six shuffled frames. They were re-cut into play order into:

- `Assets/Art/Sprites/Player/WalkDiagonalDown/Frame_0.png` … `Frame_5.png`
- `Assets/Art/Sprites/Player/WalkDiagonalUp/Frame_0.png` … `Frame_5.png`

The ordered contact sheets are `diagonal-down-walk-order.png` and `diagonal-up-walk-order.png` in this
folder. `extract_34_walk_frames.py` reproduces the cut from the root sheets.

## Order

Both cycles use the same two-step structure as the straight front/back cycles:

`contact right → pass → swing left → contact left → pass → swing right`

| Output frame | 34-front sheet column | 34-back sheet column | Role |
|---|---|---|---|
| Frame_0 | col 1 | col 3 | contact right foot |
| Frame_1 | col 4 | col 1 | pass / weight shift |
| Frame_2 | col 2 | col 5 | swing left foot |
| Frame_3 | col 5 | col 0 | contact left foot |
| Frame_4 | col 0 | col 4 | pass / weight shift |
| Frame_5 | col 3 | col 2 | swing right foot |

Both sheets are authored facing screen left, matching `Player_34_front.png` and `Player_34_back.png`, so
the leftward diagonals play them unflipped and the rightward diagonals mirror them with `flipX`.

## Cut settings

- 34-front matte: the white JPEG paper is flood-filled from the sheet border (so the enclosed bright cyan
  eyes stay opaque), the anti-aliased outline rim is un-mixed from white, and stray JPEG specks are dropped.
- 34-back matte: the existing transparent alpha is used directly.
- One constant scale per sheet, not per frame: 34-front is already target size (`1.0`), 34-back is scaled
  by `mean_front_height / mean_back_height` (`0.6766`) so both sheets draw the same silhouette height while
  keeping each sheet's own relative frame height changes.
- Each frame is centred by its solid alpha bbox (`alpha >= 60`) on a `256 × 256` transparent canvas; no
  vertical offset is baked in because the runtime hop supplies the bob.
- Import: Single sprite, centre pivot `(0.5, 0.5)`, PPU `230`, trilinear filter, mipmaps on, max size
  `1024`, matching `WalkFront`/`WalkBack`.
