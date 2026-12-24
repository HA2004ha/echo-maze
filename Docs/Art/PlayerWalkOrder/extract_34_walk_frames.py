#!/usr/bin/env python3
"""Re-cut the 3/4 (34) front/back walk sheets into ordered 256 px frames.

Run from the project root. Requires Pillow, numpy and scipy.
"""
from PIL import Image, ImageDraw
import numpy as np
from scipy import ndimage
import os

ORDER = {
    "diagonal-down": [1, 4, 2, 5, 0, 3],
    "diagonal-up": [3, 1, 5, 0, 4, 2],
}
LABELS = ["contact R", "pass", "swing L", "contact L", "pass", "swing R"]
CANVAS = 256
SOLID_ALPHA = 60

SOURCES = {
    "diagonal-down": "34-front-walking-sheet.jpeg",
    "diagonal-up": "34-back-walking-sheet.png",
}
OUT_DIRS = {
    "diagonal-down": "Assets/Art/Sprites/Player/WalkDiagonalDown",
    "diagonal-up": "Assets/Art/Sprites/Player/WalkDiagonalUp",
}


def front_matte(path):
    """Cut the painted white JPEG background without eating the bright cyan eyes."""
    rgb = np.array(Image.open(path).convert("RGB")).astype(np.float32)
    # Flood only the white background connected to the sheet border. The eyes are enclosed by
    # cyan and never join this region, so they stay opaque.
    near_white = rgb.min(axis=2) >= 242
    seeds = np.zeros_like(near_white)
    seeds[0, :] = seeds[-1, :] = True
    seeds[:, 0] = seeds[:, -1] = True
    bg = ndimage.binary_propagation(seeds & near_white, mask=near_white)
    # The anti-aliased rim is a blend of the dark outline with the white paper. Recover alpha and
    # un-mix the white so the cut does not carry a pale fringe onto the dark room.
    band = ndimage.binary_dilation(bg, iterations=2) & ~bg
    alpha = np.where(bg, 0.0, 1.0)
    edge = band & (rgb.min(axis=2) > 80)
    # Edge luminance: white paper 255, ink outline near 10.
    lum = rgb.mean(axis=2)
    a = np.clip((255.0 - lum) / (255.0 - 10.0), 0.0, 1.0)
    alpha = np.where(edge, a, alpha)
    out = np.zeros((*rgb.shape[:2], 4), dtype=np.float32)
    safe = np.maximum(alpha, 1e-4)[..., None]
    out[:, :, :3] = np.where(alpha[..., None] > 0,
                             np.clip((rgb - (1.0 - alpha[..., None]) * 255.0) / safe, 0, 255),
                             0)
    out[:, :, 3] = alpha * 255.0
    # Drop stray JPEG specks / paper noise that is not attached to the figure.
    solid = out[:, :, 3] > 20
    lab, count = ndimage.label(solid)
    if count:
        sizes = ndimage.sum(solid, lab, range(1, count + 1))
        keep = np.zeros(count + 1, dtype=bool)
        keep[1:] = sizes >= 150
        out[~keep[lab]] = 0
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA")


def alpha_matte(path):
    im = Image.open(path).convert("RGBA")
    arr = np.array(im)
    # Keep only real opaque figure components (drop stray edge alpha).
    solid = arr[:, :, 3] > 20
    lab, count = ndimage.label(solid)
    if count:
        sizes = ndimage.sum(solid, lab, range(1, count + 1))
        keep = np.zeros(count + 1, dtype=bool)
        keep[1:] = sizes >= 150
        arr[~keep[lab]] = 0
    return Image.fromarray(arr, "RGBA")


def runs_of(arr, alpha_threshold=20):
    mask = arr[:, :, 3] > alpha_threshold
    xs = np.where(mask.sum(axis=0) > 0)[0]
    runs = []
    start = prev = xs[0]
    for x in xs[1:]:
        if x > prev + 1:
            runs.append((start, prev))
            start = x
        prev = x
    runs.append((start, prev))
    return [r for r in runs if r[1] - r[0] > 5]


def resize_rgba(im, scale):
    """Resize straight-alpha RGBA in premultiplied space so edges do not darken or halo."""
    if abs(scale - 1.0) < 1e-6:
        return im
    arr = np.array(im).astype(np.float32)
    a = arr[:, :, 3:4] / 255.0
    size = (max(1, int(round(im.width * scale))), max(1, int(round(im.height * scale))))
    chans = []
    for i in range(3):
        prem = Image.fromarray(arr[:, :, i] * a[:, :, 0])
        chans.append(np.array(prem.resize(size, Image.LANCZOS), dtype=np.float32))
    al = np.array(Image.fromarray(arr[:, :, 3]).resize(size, Image.LANCZOS), dtype=np.float32)
    out = np.zeros((size[1], size[0], 4), dtype=np.float32)
    safe = np.maximum(al / 255.0, 1e-4)
    for i in range(3):
        out[:, :, i] = np.clip(chans[i] / safe, 0, 255)
    out[:, :, 3] = np.clip(al, 0, 255)
    return Image.fromarray(out.astype(np.uint8), "RGBA")


def solid_bbox(im):
    arr = np.array(im)
    ys, xs = np.where(arr[:, :, 3] >= SOLID_ALPHA)
    return xs.min(), xs.max(), ys.min(), ys.max()


def main():
    os.makedirs("Docs/Art/PlayerWalkOrder", exist_ok=True)
    sheets = {}
    solid_heights = {}

    for name in ("diagonal-down", "diagonal-up"):
        path = SOURCES[name]
        im = front_matte(path) if path.endswith((".jpeg", ".jpg")) else alpha_matte(path)
        arr = np.array(im)
        runs = runs_of(arr)
        assert len(runs) == 6, (name, runs)
        frames = []
        heights = []
        for col, (x0, x1) in enumerate(runs):
            left = max(0, x0 - 8)
            right = min(arr.shape[1], x1 + 9)
            crop = im.crop((left, 0, right, arr.shape[0]))
            ca = np.array(crop)
            solid = ca[:, :, 3] >= SOLID_ALPHA
            ys, xs = np.where(solid)
            top, bot = ys.min(), ys.max()
            lch, rch = xs.min(), xs.max()
            heights.append(bot - top + 1)
            frames.append((col, crop, (x0, x1), (top, bot), (lch, rch)))
        sheets[name] = frames
        solid_heights[name] = float(np.mean(heights))

    # One constant scale per sheet: keep the retained relative frame height, bring the 34-back
    # sheet (higher source resolution) onto the same ~227 px silhouette height as 34-front.
    target_height = solid_heights["diagonal-down"]
    scales = {
        "diagonal-down": 1.0,
        "diagonal-up": target_height / solid_heights["diagonal-up"],
    }

    for name in ("diagonal-down", "diagonal-up"):
        frames = sheets[name]
        scale = scales[name]
        out_dir = OUT_DIRS[name]
        os.makedirs(out_dir, exist_ok=True)
        for f in os.listdir(out_dir):
            if f.endswith(".png"):
                os.remove(os.path.join(out_dir, f))

        prepared = []
        for col, crop, run, (top, bot), _ in frames:
            scaled = resize_rgba(crop, scale)
            l, r, t, b = solid_bbox(scaled)
            cx = (l + r) / 2.0
            cy = (t + b) / 2.0
            can = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
            can.alpha_composite(scaled, (int(round(CANVAS / 2.0 - cx)),
                                         int(round(CANVAS / 2.0 - cy))))
            ca = np.array(can)
            cy2, cx2 = np.where(ca[:, :, 3] >= SOLID_ALPHA)
            assert cy2.min() > 1 and cy2.max() < CANVAS - 2, (name, col, "vertical clip", cy2.min(), cy2.max())
            assert cx2.min() > 1 and cx2.max() < CANVAS - 2, (name, col, "horizontal clip", cx2.min(), cx2.max())
            prepared.append((col, can, run, (top, bot)))

        out = Image.new("RGBA", (6 * 270, 360), (8, 12, 16, 255))
        draw = ImageDraw.Draw(out)
        print(f"\n{name} order (scale {scale:.4f}):")
        for out_idx, col in enumerate(ORDER[name]):
            col, can, run, (top, bot) = prepared[col]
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
