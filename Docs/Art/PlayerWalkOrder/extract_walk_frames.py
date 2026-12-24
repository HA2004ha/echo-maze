#!/usr/bin/env python3
"""Re-cut front-walking-sheet.png and back-walking-sheet.png into ordered 256 px frames.

Run from the project root. Requires Pillow and numpy.
"""
from PIL import Image, ImageDraw
import numpy as np
import os

ORDER = {
    "front": [2, 0, 3, 5, 4, 1],
    "back": [3, 1, 2, 5, 0, 4],
}
LABELS = ["contact R", "pass", "swing L", "contact L", "pass", "swing R"]
CANVAS = 256


def runs_of(arr):
    mask = arr[:, :, 3] > 10
    cols = mask.sum(axis=0)
    xs = np.where(cols > 0)[0]
    runs = []
    start = prev = xs[0]
    for x in xs[1:]:
        if x > prev + 1:
            runs.append((start, prev))
            start = x
        prev = x
    runs.append((start, prev))
    # Drop isolated faint-pixel runs (the sheets have a few stray edge pixels).
    return [r for r in runs if r[1] - r[0] > 5]


def main():
    os.makedirs("Docs/Art/PlayerWalkOrder", exist_ok=True)
    for name in ("front", "back"):
        im = Image.open(f"{name}-walking-sheet.png").convert("RGBA")
        arr = np.array(im)
        runs = runs_of(arr)
        assert len(runs) == 6, (name, runs)
        frames = []
        for col, (x0, x1) in enumerate(runs):
            l = max(0, x0 - 6)
            r = min(arr.shape[1], x1 + 7)
            sub = arr[:, l:r, :]
            solid = sub[:, :, 3] > 60
            ys, xs = np.where(solid)
            top, bot = ys.min(), ys.max()
            left, right = xs.min(), xs.max()
            cx = (left + right) / 2.0 + l
            cy = (top + bot) / 2.0
            crop = im.crop((l, 0, r, arr.shape[0]))
            can = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
            can.paste(crop, (l + int(round(CANVAS / 2.0 - cx)), int(round(CANVAS / 2.0 - cy))))
            ca = np.array(can)
            cy2, cx2 = np.where(ca[:, :, 3] > 60)
            assert cy2.min() > 2 and cy2.max() < CANVAS - 3, (name, col, "vertical clip")
            assert cx2.min() > 2 and cx2.max() < CANVAS - 3, (name, col, "horizontal clip")
            frames.append((col, can, (x0, x1), (top, bot)))

        folder = "WalkFront" if name == "front" else "WalkBack"
        out_dir = f"Assets/Art/Sprites/Player/{folder}"
        os.makedirs(out_dir, exist_ok=True)
        for f in os.listdir(out_dir):
            if f.endswith(".png"):
                os.remove(os.path.join(out_dir, f))

        out = Image.new("RGBA", (6 * 270, 360), (8, 12, 16, 255))
        draw = ImageDraw.Draw(out)
        print(f"\n{name} order:")
        for out_idx, col in enumerate(ORDER[name]):
            col, can, run, (top, bot) = frames[col]
            can.save(f"{out_dir}/Frame_{out_idx}.png")
            tile = Image.new("RGBA", (CANVAS, CANVAS), (8, 12, 16, 255))
            tile.alpha_composite(can)
            tile = tile.resize((250, 250), Image.LANCZOS)
            out.alpha_composite(tile, (out_idx * 270 + 10, 80))
            draw.text((out_idx * 270 + 10, 10), f"{name} Frame_{out_idx}  <- sheet col {col}",
                      fill=(255, 220, 120, 255))
            draw.text((out_idx * 270 + 10, 30), LABELS[out_idx], fill=(140, 230, 255, 255))
            draw.text((out_idx * 270 + 10, 50), f"run x{run[0]}-{run[1]} y{top}-{bot}",
                      fill=(160, 200, 220, 255))
            print(f"  Frame_{out_idx} <- col{col}  run x{run[0]}-{run[1]} bbox y{top}-{bot}")
        out.save(f"Docs/Art/PlayerWalkOrder/{name}-walk-order.png")


if __name__ == "__main__":
    main()
