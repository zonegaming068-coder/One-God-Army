#!/usr/bin/env python3
"""Cuts hand-laid strips (uneven spacing, mixed scales) into even cells: frames are given as groups of
alpha column segments; each frame is scaled, anchored by its torso column and feet, and pasted into a
CW x CH cell (feet at FEET). Used for the CraftPix knight (Fallen Titan)."""
import json, os, sys
from PIL import Image

CW, CH, FEET = 128, 100, 96


def segments(a, thr=40):
    m = a.point(lambda v: 255 if v > thr else 0)
    cols = [m.crop((x, 0, x + 1, a.height)).getbbox() is not None for x in range(a.width)]
    segs, st = [], None
    for x, c in enumerate(cols + [False]):
        if c and st is None: st = x
        if not c and st is not None: segs.append((st, x)); st = None
    return segs


def split(path, groups, scale, out):
    s = Image.open(path).convert("RGBA")
    a = s.getchannel("A")
    segs = segments(a)
    bounds = []
    for g in groups:
        bounds.append((segs[g[0]][0], segs[g[-1]][1]))
    cells = []
    for i, (x0, x1) in enumerate(bounds):
        # extend to the middle of the gap to the neighbours so nothing is clipped
        lo = (bounds[i - 1][1] + x0) // 2 if i else 0
        hi = (x1 + bounds[i + 1][0]) // 2 if i + 1 < len(bounds) else s.width
        fr = Image.new("RGBA", s.size)
        fr.paste(s.crop((lo, 0, hi, s.height)), (lo, 0))
        fr = fr.crop((lo, 0, hi, s.height))
        bb = fr.getchannel("A").getbbox()
        feet = bb[3]
        # torso column: densest column in the band 30-60% of a standing height above the feet
        sh = 64 / scale
        band = fr.getchannel("A").crop((0, max(0, int(feet - 0.6 * sh)), fr.width, int(feet - 0.3 * sh)))
        cnt = [sum(1 for v in band.crop((x, 0, x + 1, band.height)).getdata() if v > 40) for x in range(band.width)]
        best = max(cnt)
        xs = [x for x, c in enumerate(cnt) if c >= best * 0.7]
        cx = (min(xs) + max(xs)) / 2
        if scale != 1:
            fr = fr.resize((max(1, round(fr.width * scale)), max(1, round(fr.height * scale))), Image.NEAREST)
            cx *= scale; feet *= scale
        cell = Image.new("RGBA", (CW, CH))
        cell.paste(fr, (round(CW / 2 - cx), round(FEET - feet)), fr)
        cells.append(cell)
    strip = Image.new("RGBA", (CW * len(cells), CH))
    for i, c in enumerate(cells):
        strip.paste(c, (i * CW, 0))
    strip.save(out)
    return len(cells)


if __name__ == "__main__":
    src = sys.argv[1]
    spec = json.load(open(sys.argv[2]))
    os.makedirs(os.path.join(src, "strips"), exist_ok=True)
    for name, (groups, scale) in spec.items():
        n = split(os.path.join(src, name + ".png"), groups, scale, os.path.join(src, "strips", name + ".png"))
        print(name, n)
