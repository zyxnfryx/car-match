#!/usr/bin/env python3
"""Lock mascot body pixels to idle and paint distinct happy/cheer faces.

Body pixels outside the windshield/eyes/mouth mask are copied pixel-for-pixel
from mascot_idle.png so blink/happy/cheer cannot shimmer. Happy and cheer get
a warmer squinting smile. Output stays 768x768 RGBA with idle's alpha edge.
"""
from __future__ import print_function

import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
IDLE = os.path.join(ROOT, "Assets/_Project/Art/Mascot/mascot_idle.png")
HAPPY = os.path.join(ROOT, "Assets/_Project/Art/Mascot/mascot_happy.png")
CHEER = os.path.join(ROOT, "Assets/_Project/Art/Mascot/mascot_cheer.png")
BLINK = os.path.join(ROOT, "Assets/_Project/Resources/UI/mascot_blink.png")
SRC = os.path.join(os.path.dirname(__file__), "src")
BLINK_SRC = os.environ.get("MASCOT_BLINK_SRC", os.path.join(SRC, "mascot_blink_orig.png"))
HAPPY_SRC = os.environ.get(
    "MASCOT_HAPPY_SRC",
    os.path.join(SRC, "mascot_happy_gen.jpg"),
)
CHEER_SRC = os.environ.get(
    "MASCOT_CHEER_SRC",
    os.path.join(SRC, "mascot_cheer_squint.jpg"),
)

W = H = 768
# Windshield + eyes. Mouth/smile sit in a second ellipse on the grille.
WIND = dict(cx=384.0, cy=268.0, rx=232.0, ry=104.0)
MOUTH = dict(cx=384.0, cy=508.0, rx=158.0, ry=54.0)
# Measured on idle: sclera sits in the windshield, pupils near y=285.
EYE_L = dict(cx=280.0, cy=286.0, rx=72.0, ry=42.0)
EYE_R = dict(cx=488.0, cy=286.0, rx=72.0, ry=42.0)


def load_rgba(path):
    im = Image.open(path).convert("RGBA")
    if im.size != (W, H):
        raise SystemExit("%s is %s, expected 768x768" % (path, im.size))
    return im


def ellipse_mask(shape, spec, feather=1.6):
    h, w = shape
    yy, xx = np.mgrid[0:h, 0:w]
    nx = (xx - spec["cx"]) / spec["rx"]
    ny = (yy - spec["cy"]) / spec["ry"]
    d = np.sqrt(nx * nx + ny * ny)
    m = np.clip((1.0 - d) * spec["rx"] / max(feather, 0.001), 0.0, 1.0)
    return m.astype(np.float32)


def face_mask():
    wind = ellipse_mask((H, W), WIND, feather=2.2)
    mouth = ellipse_mask((H, W), MOUTH, feather=2.0)
    return np.clip(np.maximum(wind, mouth), 0.0, 1.0)


def hard_face_mask():
    return face_mask() >= 0.5


def lock_to_idle(idle, painted, mask):
    """Outside the face mask, every channel including alpha comes from idle."""
    out = idle.copy()
    sel = mask >= 0.5
    out[sel] = painted[sel]
    # Keep idle's exact silhouette so no halo appears at the cutout edge.
    out[:, :, 3] = idle[:, :, 3]
    # Restore idle RGB wherever idle is fully transparent.
    clear = idle[:, :, 3] == 0
    out[clear] = idle[clear]
    return out


def composite_blink(idle_im, blink_im, mask):
    idle = np.array(idle_im)
    blink = np.array(blink_im)
    painted = idle.copy()
    sel = mask >= 0.5
    painted[sel] = blink[sel]
    locked = lock_to_idle(idle, painted, mask)
    return Image.fromarray(locked, "RGBA")


def _sample(arr, x, y):
    h, w = arr.shape[:2]
    x = np.clip(x, 0, w - 1)
    y = np.clip(y, 0, h - 1)
    x0 = np.floor(x).astype(np.int32)
    y0 = np.floor(y).astype(np.int32)
    x1 = np.clip(x0 + 1, 0, w - 1)
    y1 = np.clip(y0 + 1, 0, h - 1)
    wx = (x - x0)[..., None]
    wy = (y - y0)[..., None]
    ia = arr[y0, x0].astype(np.float32)
    ib = arr[y0, x1].astype(np.float32)
    ic = arr[y1, x0].astype(np.float32)
    id_ = arr[y1, x1].astype(np.float32)
    top = ia * (1.0 - wx) + ib * wx
    bot = ic * (1.0 - wx) + id_ * wx
    return top * (1.0 - wy) + bot * wy


def squint_eye(arr, eye, amount):
    """Turn idle's painted eye into a warm smiling squint.

    Upper lid drops a little; the lower lid rises into a cheek-smile so the
    remaining opening is a crescent, not a heavy angry lid.
    """
    h, w = arr.shape[:2]
    cx, cy, rx, ry = eye["cx"], eye["cy"], eye["rx"], eye["ry"]
    yy, xx = np.mgrid[0:h, 0:w]
    nx = (xx - cx) / rx
    ny = (yy - cy) / ry
    inside = (nx * nx + ny * ny) <= 1.08
    # Smiling lids: opening is thinner, bottom curves up toward the centre.
    top = cy - ry * (0.42 - 0.10 * amount) + (nx * nx) * ry * 0.10
    bot = cy + ry * (0.18 - 0.10 * amount) - (nx * nx) * ry * (0.22 + 0.08 * amount)
    glass_y = int(np.clip(cy - ry - 12.0, 0, h - 1))
    glass = arr[glass_y, int(np.clip(cx, 0, w - 1))].astype(np.float32)
    sclera = np.array([236.0, 236.0, 232.0], np.float32)
    out = arr.astype(np.float32)
    above = inside & (yy < top)
    below = inside & (yy > bot)
    edge_top = np.clip((top - yy) / 2.2, 0.0, 1.0) * inside.astype(np.float32)
    edge_bot = np.clip((yy - bot) / 2.2, 0.0, 1.0) * inside.astype(np.float32)
    for c in range(3):
        out[:, :, c] = out[:, :, c] * (1.0 - edge_top) + glass[c] * edge_top
        # Lower lid picks up a warm sclera/hood blend so it reads as a cheek squint.
        lid_col = glass[c] * 0.35 + sclera[c] * 0.15 + out[:, :, c] * 0.50
        out[:, :, c] = out[:, :, c] * (1.0 - edge_bot) + lid_col * edge_bot
    remain = inside & (yy >= top) & (yy <= bot)
    warm = remain.astype(np.float32) * (0.22 + 0.12 * amount)
    out[:, :, 0] = np.clip(out[:, :, 0] + 26.0 * warm, 0, 255)
    out[:, :, 1] = np.clip(out[:, :, 1] + 10.0 * warm, 0, 255)
    stroke_top = inside & (np.abs(yy - top) <= 1.5)
    stroke_bot = inside & (np.abs(yy - bot) <= 1.3)
    out[stroke_top, 0:3] = (32, 34, 40)
    out[stroke_bot, 0] = np.clip(out[stroke_bot, 0] * 0.55 + 70, 0, 255)
    out[stroke_bot, 1] = np.clip(out[stroke_bot, 1] * 0.55 + 42, 0, 255)
    out[stroke_bot, 2] = np.clip(out[stroke_bot, 2] * 0.55 + 36, 0, 255)
    return np.clip(out, 0, 255).astype(np.uint8)


def widen_smile(arr, amount):
    """Warp idle's painted smile wider, lift the corners, and warm the teeth."""
    h, w = arr.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = MOUTH["cx"], MOUTH["cy"]
    rx, ry = MOUTH["rx"] * 1.04, MOUTH["ry"] * 1.06
    nx = (xx - cx) / rx
    ny = (yy - cy) / ry
    dist = np.sqrt(nx * nx + ny * ny)
    inside = dist <= 1.0
    stretch = 1.0 + 0.16 * amount
    lift = (nx * nx) * (10.0 + 6.0 * amount)
    open_up = 3.0 + 2.0 * amount
    src_x = cx + (xx - cx) / stretch
    src_y = yy + lift - open_up * (1.0 - nx * nx)
    sampled = _sample(arr, src_x, src_y)
    out = arr.astype(np.float32)
    feather = np.clip((1.0 - dist) / 0.14, 0.0, 1.0)[..., None]
    mix = inside.astype(np.float32)[..., None] * feather
    out = out * (1.0 - mix) + sampled * mix
    teeth = inside & (out[:, :, 0] > 165) & (out[:, :, 1] > 160) & (out[:, :, 2] > 150)
    out[teeth, 0] = np.clip(out[teeth, 0] + 10.0 * amount, 0, 255)
    out[teeth, 1] = np.clip(out[teeth, 1] + 4.0 * amount, 0, 255)
    return np.clip(out, 0, 255).astype(np.uint8)


def idle_on_studio(idle_im):
    bg = Image.new("RGBA", idle_im.size, (12, 16, 28, 255))
    return Image.alpha_composite(bg, idle_im).convert("RGB")


def align_generated(idle_im, gen_path):
    """Resize a generated plate to 768 and search a small translation to idle."""
    gen = Image.open(gen_path).convert("RGB").resize((W, H), Image.LANCZOS)
    target = np.asarray(idle_on_studio(idle_im)).astype(np.int16)
    src = np.asarray(gen).astype(np.int16)
    idle = np.array(idle_im)
    body = idle[:, :, 3] > 20
    face = face_mask() >= 0.5
    body = body & ~face
    best = (1e18, 0, 0)
    for dy in range(-10, 11):
        for dx in range(-10, 11):
            shifted = np.roll(np.roll(src, dy, axis=0), dx, axis=1)
            diff = np.abs(target - shifted).mean(axis=2)
            score = float(diff[body].mean())
            if score < best[0]:
                best = (score, dx, dy)
    dx, dy = best[1], best[2]
    print("align %s dx=%d dy=%d body score=%.3f" % (os.path.basename(gen_path), dx, dy, best[0]))
    arr = np.roll(np.roll(np.array(gen), dy, axis=0), dx, axis=1)
    return arr


def paint_happy_face(idle_im, gen_path, cheer=False):
    """Composite an aligned generated expression into the face mask, then lock the body."""
    idle = np.array(idle_im)
    gen = align_generated(idle_im, gen_path)
    painted = idle.copy()
    mask = face_mask()
    sel = mask >= 0.5
    painted[sel, 0:3] = gen[sel, 0:3]
    painted[:, :, 3] = idle[:, :, 3]
    locked = lock_to_idle(idle, painted, mask)
    return Image.fromarray(locked, "RGBA")


def diff_outside(idle, other, mask):
    hard = mask < 0.5
    changed = np.any(idle != other, axis=2) & hard
    denom = int(hard.sum())
    n = int(changed.sum())
    pct = 0.0 if denom == 0 else 100.0 * n / float(denom)
    return n, denom, pct


def verify(idle_im, paths):
    idle = np.array(idle_im)
    mask = face_mask()
    print("face mask hard pixels: %d" % int((mask >= 0.5).sum()))
    ok = True
    for label, path in paths:
        im = load_rgba(path)
        arr = np.array(im)
        if im.size != (W, H) or im.mode != "RGBA":
            print("FAIL %s size/mode %s %s" % (label, im.size, im.mode))
            ok = False
        n, denom, pct = diff_outside(idle, arr, mask)
        print("%s outside-face diff: %d / %d px (%.4f%%)" % (label, n, denom, pct))
        if n != 0:
            ok = False
        # Halo: idle-transparent pixels must stay idle-transparent and idle RGB.
        clear = idle[:, :, 3] == 0
        if np.any(arr[clear] != idle[clear]):
            print("FAIL %s halo/edge pixels changed" % label)
            ok = False
        else:
            print("%s edge/halo: idle transparent pixels unchanged" % label)
    return ok


def main():
    idle_im = load_rgba(IDLE)
    if len(sys.argv) > 1 and sys.argv[1] == "--verify-only":
        ok = verify(idle_im, (("blink", BLINK), ("happy", HAPPY), ("cheer", CHEER)))
        return 0 if ok else 1
    blink_src = load_rgba(BLINK_SRC)
    mask = face_mask()

    blink = composite_blink(idle_im, blink_src, mask)
    happy = paint_happy_face(idle_im, HAPPY_SRC, cheer=False)
    cheer = paint_happy_face(idle_im, CHEER_SRC, cheer=True)

    blink.save(BLINK)
    happy.save(HAPPY)
    cheer.save(CHEER)

    ok = verify(idle_im, (("blink", BLINK), ("happy", HAPPY), ("cheer", CHEER)))
    # Faces must actually change, otherwise happy still reads as idle.
    idle = np.array(idle_im)
    hard = mask >= 0.5
    for label, path in (("happy", HAPPY), ("cheer", CHEER), ("blink", BLINK)):
        arr = np.array(load_rgba(path))
        changed = np.any(idle != arr, axis=2) & hard
        print("%s inside-face changed: %d px" % (label, int(changed.sum())))
        if changed.sum() < 800:
            print("FAIL %s face did not change enough" % label)
            ok = False
    if not ok:
        return 1
    print("mascot lock OK")
    return 0


if __name__ == "__main__":
    sys.exit(main())
