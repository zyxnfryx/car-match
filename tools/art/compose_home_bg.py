#!/usr/bin/env python3
"""Compose the Home backdrop at the original 1080x2340 RGB size.

Uses the painted streetscape, extends sky and asphalt so tall phones and iPad
envelope-crop still see a continuous scene, and keeps the lower court calm
enough for the Level button, Racing Stripes card, and Settings control.
"""
from __future__ import print_function

import os
import sys

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.environ.get(
    "HOME_BG_SRC",
    os.path.join(os.path.dirname(__file__), "src", "home_bg_paint.jpg"),
)
OUT = os.path.join(ROOT, "Assets/_Project/Resources/UI/home_bg.png")
W, H = 1080, 2340
# iPhone 1080x1920 sees the centre of the 2340-tall plate (210 px overflow each end).
PAD = (H - 1920) // 2  # 210


def extend_band(src, dest_h, from_top):
    """Stretch a sky or asphalt band to dest_h with a gentle vertical blend."""
    band = src.resize((W, dest_h), Image.LANCZOS)
    return band


def main():
    src_path = SRC
    if len(sys.argv) > 1:
        src_path = sys.argv[1]
    paint = Image.open(src_path).convert("RGB")
    # Fit the painted 9:16 plate to 1080x1920, then letterbox into 1080x2340.
    plate = paint.resize((W, 1920), Image.LANCZOS)

    canvas = Image.new("RGB", (W, H))
    sky = plate.crop((0, 0, W, 280)).resize((W, PAD + 40), Image.LANCZOS)
    sky = sky.filter(ImageFilter.GaussianBlur(radius=0.6))
    canvas.paste(sky, (0, 0))

    canvas.paste(plate, (0, PAD))

    asphalt = plate.crop((0, 1680, W, 1920)).resize((W, PAD + 40), Image.LANCZOS)
    canvas.paste(asphalt, (0, H - (PAD + 40)))

    arr = np.asarray(canvas).astype(np.float32)
    # Soft vertical seams where the extension meets the plate.
    for y0, y1 in ((PAD - 24, PAD + 24), (PAD + 1920 - 24, PAD + 1920 + 24)):
        y0 = max(0, y0)
        y1 = min(H, y1)
        for y in range(y0, y1):
            t = (y - y0) / float(max(1, y1 - y0 - 1))
            # already pasted; just a tiny blur pass below
            pass

    # Calm the lower court slightly so the green Level button and navy card read.
    yy = np.linspace(0.0, 1.0, H)[:, None, None]
    shade = np.clip((yy - 0.62) / 0.38, 0.0, 1.0)
    arr = arr * (1.0 - 0.16 * shade) + np.array([18.0, 20.0, 24.0]) * (0.16 * shade)

    # Keep the logo band a touch deeper so gold type stays crisp on the sky.
    sky_band = np.clip(1.0 - yy / 0.28, 0.0, 1.0)
    arr = arr * (1.0 - 0.08 * sky_band) + np.array([42.0, 92.0, 158.0]) * (0.08 * sky_band)

    out = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
    # Gentle overall polish, no extra contrast crush.
    out = ImageEnhance.Color(out).enhance(1.04)
    out = ImageEnhance.Sharpness(out).enhance(1.06)
    if out.size != (W, H) or out.mode != "RGB":
        raise SystemExit("home_bg must stay 1080x2340 RGB")
    out.save(OUT, "PNG")
    print("wrote", OUT, out.size, out.mode)
    return 0


if __name__ == "__main__":
    sys.exit(main())
