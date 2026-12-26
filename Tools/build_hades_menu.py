#!/usr/bin/env python3
"""Full-resolution Hades idle for the big menu portraits (the battle idle is downscaled to 194x170 cells, which
looks soft and pixelated when the home screen shows it at ~560 px). Takes every 4th of the 240 approved idle
frames (60 frames, 15 fps, same 4 s loop) from ArtSource/HadesFinal at source size, cropped to their union box,
and packs them into Assets/_Game/Art/Characters/HadesMenu/hades_menu_p0/p1.png (frame rects: ArtSource/HadesFinal/menu_frames.json)."""
import json
from PIL import Image

SRC = "ArtSource/HadesFinal/Sprites/Gameplay/Idle_%02d.png"
OUT = "Assets/_Game/Art/Characters/HadesMenu/"
BOX = (8, 60, 350, 358)  # union of all idle frames (11,64,346,354) plus a small margin
W, H = BOX[2] - BOX[0], BOX[3] - BOX[1]
STEP, COLS = 4, 2048 // W
ROWS = 2048 // H
frames = []
for i in range(0, 240, STEP):
    s = Image.open(SRC % (i // 16 + 1))
    c = i % 16
    frames.append(s.crop((c % 4 * 384 + BOX[0], c // 4 * 384 + BOX[1], c % 4 * 384 + BOX[2], c // 4 * 384 + BOX[3])))
per = COLS * ROWS
pages, rects = [], []
for p in range(0, len(frames), per):
    chunk = frames[p:p + per]
    rows = (len(chunk) + COLS - 1) // COLS
    ph = 2048 if rows * H > 1024 else 1024
    page = Image.new("RGBA", (2048, ph))
    for k, f in enumerate(chunk):
        x, y = k % COLS * W, k // COLS * H
        page.paste(f, (x, y))
        rects.append({"page": len(pages), "x": x, "y": ph - y - H, "w": W, "h": H})
    page.save(OUT + "hades_menu_p%d.png" % len(pages))
    pages.append(ph)
# pivot: feet of the source cell (384 cell, feet ~y=354, body centre x~192) in crop space, y from the bottom
json.dump({"cell": [W, H], "pivot": [(192 - BOX[0]) / W, (BOX[3] - 354) / H], "fps": 60 / STEP,
           "frames": rects}, open("ArtSource/HadesFinal/menu_frames.json", "w"), indent=0)
print(len(frames), "frames", len(pages), "pages", W, H, COLS, ROWS)
