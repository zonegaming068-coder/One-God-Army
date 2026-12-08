#!/usr/bin/env python3
"""
Builds the runtime Zeus sprite atlases from the raw asset pack in ArtSource/Zeus.

What it does (Pillow only, no numpy):
  1. Turns Gameplay/Zeus_Base.png (the approved gameplay idle pose) into one cell that is
     registered (scale + offset) onto the pack's Idle frame 0, so the idle and the clips share
     one scale and one ground pivot.
  2. For Attack / Hit / Death it measures the scale/offset drift of the first and last frame
     against that idle cell and corrects every frame with a linearly interpolated transform
     (so the clip still moves exactly as drawn, but starts and ends on the idle silhouette:
     no pop or bounce when the Animator switches states).
  3. Drops Attack source frames 3 and 4 (the bolt dips down in the front hand and then teleports
     to the throwing hand) - the swap is masked in game by a lightning spark event instead.
  4. Crops every cell to a common 368x320 box with the feet on one pivot and writes one atlas per
     clip plus zeus_sprites.json (frame timings, pivot, impact frame, muzzle point).
  5. Writes the selection portrait (max 1024 px) and a soft character mask used by the
     selection shader to animate the figure while the background stays still.

Run:  python3 Tools/build_zeus_sprites.py
"""
import json, os
from PIL import Image, ImageChops, ImageFilter, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "ArtSource", "Zeus")
OUT = os.path.join(ROOT, "Assets", "_Game", "Art", "Characters", "Zeus")
UI_OUT = os.path.join(ROOT, "Assets", "_Game", "Art", "UI", "Gods")

CELL = 384
PIVOT = (192, 336)            # feet in source cell coordinates (x, y from top)
CROP = (8, 32, 376, 352)      # common output box -> 368 x 320
OW, OH = CROP[2] - CROP[0], CROP[3] - CROP[1]


def frame(clip, i):
    return Image.open(os.path.join(SRC, "Gameplay", "Frames", clip, "Zeus_%s_%02d.png" % (clip, i))).convert("RGBA")


def mask(im, thr=128):
    return im.split()[3].point(lambda v: 255 if v > thr else 0)


def iou(a, b):
    inter = ImageChops.multiply(a, b).histogram()[255]
    uni = ImageChops.lighter(a, b).histogram()[255]
    return inter / max(1, uni)


def transform(im, s, dx, dy, size=CELL):
    """Scale about PIVOT then offset; premultiplied resample so edges do not get dark fringes."""
    w = round(im.width * s)
    h = round(im.height * s)
    scaled = im.convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA") if im.mode == "RGBA" else im.resize((w, h), Image.LANCZOS)
    out = Image.new(im.mode, (size, size), (0, 0, 0, 0) if im.mode == "RGBA" else 0)
    ox = round(PIVOT[0] - PIVOT[0] * s) + dx
    oy = round(PIVOT[1] - PIVOT[1] * s) + dy
    out.paste(scaled, (ox, oy))
    return out


def register(moving_mask, ref_mask, s_range, d_range, step_s, step_d=1):
    best = (-1, 1.0, 0, 0)
    s = s_range[0]
    while s <= s_range[1] + 1e-9:
        for dx in range(d_range[0], d_range[1] + 1, step_d):
            for dy in range(d_range[0], d_range[1] + 1, step_d):
                sc = iou(transform(moving_mask, s, dx, dy), ref_mask)
                if sc > best[0]:
                    best = (sc, s, dx, dy)
        s += step_s
    return best


def fit(moving, ref_mask):
    m = mask(moving)
    c = register(m, ref_mask, (0.95, 1.05), (-10, 10), 0.01, 2)
    # fine pass around the coarse result
    best = (-1, 1, 0, 0)
    s = c[1] - 0.008
    while s <= c[1] + 0.008 + 1e-9:
        for dx in range(c[2] - 2, c[2] + 3):
            for dy in range(c[3] - 2, c[3] + 3):
                sc = iou(transform(m, s, dx, dy), ref_mask)
                if sc > best[0]:
                    best = (sc, s, dx, dy)
        s += 0.004
    return best


def base_cell(idle0):
    """Zeus_Base.png -> 384 cell aligned onto the pack's idle frame 0."""
    base = Image.open(os.path.join(SRC, "Gameplay", "Zeus_Base.png")).convert("RGBA")
    bb = mask(base).getbbox()
    ib = mask(idle0).getbbox()
    k = (ib[3] - ib[1]) / (bb[3] - bb[1])
    small = base.crop(bb).convert("RGBa").resize((round((bb[2] - bb[0]) * k), round((bb[3] - bb[1]) * k)), Image.LANCZOS).convert("RGBA")
    cell = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    cell.paste(small, (ib[0] + ((ib[2] - ib[0]) - small.width) // 2, ib[3] - small.height))
    r = fit(cell, mask(idle0))
    print("base->idle0", r)
    return transform(cell, r[1], r[2], r[3]), r


def fit_feet_locked(moving, ref_mask, ref_feet):
    """Scale + horizontal fit with the feet pinned to the reference ground line (no vertical pop)."""
    m = mask(moving)
    fb = m.getbbox()[3]
    best = (-1, 1, 0, 0)
    s = 0.94
    while s <= 1.06 + 1e-9:
        dy = round(ref_feet - (PIVOT[1] + (fb - PIVOT[1]) * s))
        for dx in range(-10, 11):
            sc = iou(transform(m, s, dx, dy), ref_mask)
            if sc > best[0]:
                best = (sc, s, dx, dy)
        s += 0.005
    return best


def clip_frames(name, count, ref_mask, keep=None, hold_start=False):
    first, last = frame(name, 0), frame(name, count - 1)
    a = fit_feet_locked(first, ref_mask, ref_mask.getbbox()[3]) if hold_start else fit(first, ref_mask)
    b = a if hold_start else fit(last, ref_mask)
    print(name, "start", a, "end", b)
    out = []
    idx = keep if keep is not None else list(range(count))
    for i in idx:
        t = i / (count - 1)
        s = a[1] + (b[1] - a[1]) * t
        dx = round(a[2] + (b[2] - a[2]) * t)
        dy = round(a[3] + (b[3] - a[3]) * t)
        out.append(transform(frame(name, i), s, dx, dy))
    return out, (a, b)


def crop(im):
    return im.crop(CROP)


def atlas(cells, cols, path):
    rows = (len(cells) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * OW, rows * OH), (0, 0, 0, 0))
    for i, c in enumerate(cells):
        sheet.paste(crop(c), ((i % cols) * OW, (i // cols) * OH))
    # clean fully transparent pixels' colour so texture compression does not bleed halos
    r, g, b, a = sheet.split()
    zero = a.point(lambda v: 0 if v == 0 else 255)
    sheet = Image.merge("RGBA", [ImageChops.multiply(ch, zero) for ch in (r, g, b)] + [a])
    sheet.save(path, optimize=True)
    return cols, rows


def bolt_tip(im):
    """Rightmost opaque pixel of the bright bolt in the impact frame, in output-cell coordinates."""
    px = im.load()
    best = None
    for x in range(CELL - 1, 0, -1):
        for y in range(0, CELL):
            r, g, b, a = px[x, y]
            if a > 160 and b > 200 and r < 200:
                best = (x, y)
                break
        if best:
            break
    return best


def selection():
    os.makedirs(UI_OUT, exist_ok=True)
    src = Image.open(os.path.join(SRC, "Selection", "Zeus_Selection.png")).convert("RGB")
    k = 1024 / max(src.size)
    sel = src.resize((round(src.width * k), round(src.height * k)), Image.LANCZOS)
    sel.save(os.path.join(UI_OUT, "Zeus_Selection.png"), optimize=True)
    # Soft figure mask (white = Zeus, black = sky/temple/clouds). Hand-traced on the 1199x1312 source.
    W, H = 240, 262
    m = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    poly = [(0.30, 0.00), (0.58, 0.00), (0.60, 0.10), (0.66, 0.22), (0.78, 0.30), (0.82, 0.22), (0.92, 0.24),
            (0.95, 0.40), (0.93, 0.55), (1.00, 0.58), (1.00, 1.00), (0.00, 1.00), (0.00, 0.47), (0.06, 0.30),
            (0.10, 0.22), (0.22, 0.14), (0.28, 0.06)]
    d.polygon([(x * W, y * H) for x, y in poly], fill=255)
    m = m.filter(ImageFilter.GaussianBlur(9))
    m.save(os.path.join(UI_OUT, "Zeus_Selection_Mask.png"), optimize=True)
    print("selection", sel.size)


def main():
    os.makedirs(OUT, exist_ok=True)
    manifest = json.load(open(os.path.join(SRC, "manifest.json")))
    idle0 = frame("Idle", 0)
    idle_cell, base_fit = base_cell(idle0)
    ref = mask(idle_cell)

    attack_keep = [0, 1, 2, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15]
    attack, af = clip_frames("Attack", 16, ref, attack_keep)
    hit, hf = clip_frames("Hit", 12, ref)
    death, df = clip_frames("Death", 16, ref, hold_start=True)

    meta = {"cell": [OW, OH], "pivot": [(PIVOT[0] - CROP[0]) / OW, 1 - (PIVOT[1] - CROP[1]) / OH], "pixelsPerUnit": 128, "clips": {}}
    meta["clips"]["Idle"] = {"atlas": "Zeus_Idle.png", "count": 1, "cols": 1, "frameMs": [4000], "loop": True,
                             "note": "Zeus_Base.png registered onto Idle frame 0; 60 fps breathing is procedural (approved reference)"}
    atlas([idle_cell], 1, os.path.join(OUT, "Zeus_Idle.png"))
    c, _ = atlas(attack, 4, os.path.join(OUT, "Zeus_Attack.png"))
    impact = attack_keep.index(10)
    tip = bolt_tip(attack[impact])
    meta["clips"]["Attack"] = {"atlas": "Zeus_Attack.png", "count": len(attack), "cols": c, "frameMs": [80] * len(attack), "loop": False,
                               "sourceFrames": attack_keep, "impactFrame": impact, "swapFrames": [attack_keep.index(5), attack_keep.index(13)],
                               "muzzle": [(tip[0] - CROP[0]) / OW, 1 - (tip[1] - CROP[1]) / OH] if tip else [0.95, 0.5],
                               "fit": [af[0][1:], af[1][1:]]}
    c, _ = atlas(hit, 4, os.path.join(OUT, "Zeus_Hit.png"))
    meta["clips"]["Hit"] = {"atlas": "Zeus_Hit.png", "count": len(hit), "cols": c, "frameMs": manifest["clips"]["Hit"]["sourceFrameDurationMs"], "loop": False, "fit": [hf[0][1:], hf[1][1:]]}
    c, _ = atlas(death, 4, os.path.join(OUT, "Zeus_Death.png"))
    meta["clips"]["Death"] = {"atlas": "Zeus_Death.png", "count": len(death), "cols": c, "frameMs": manifest["clips"]["Death"]["sourceFrameDurationMs"], "loop": False, "holdLastFrame": True, "fit": [df[0][1:]]}
    meta["baseFit"] = base_fit[1:]
    json.dump(meta, open(os.path.join(ROOT, "ArtSource", "Zeus", "zeus_sprites.json"), "w"), indent=2)
    selection()
    print(json.dumps(meta, indent=1))


if __name__ == "__main__":
    main()
