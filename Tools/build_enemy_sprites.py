#!/usr/bin/env python3
"""
Builds the runtime enemy atlases from the prototype enemy pack in ArtSource/Enemies
(ONE_GOD_ARMY_All_48_Enemies.zip, unpacked there: manifest.json + Sprites/<world>/<id>/*.png).

Per enemy it:
  1. slices only the populated cells of every sheet (4 columns, row-major from the top-left);
  2. crops every frame to ONE box shared by all of that enemy's clips (union of the alpha bounds),
     so the ground pivot is identical in every clip and nothing jumps between states;
  3. scales to the on-screen size (normal 256 px frames x0.75, boss 512 px frames x0.8) - the
     source is never upscaled;
  4. de-duplicates identical frames (the pack repeats frames, e.g. idle has 5 unique of 8);
  5. packs the unique frames into one small atlas per enemy (loaded only when that enemy is
     used, i.e. per world) and writes enemy_sprites.json with clip frame indices, fps, impact
     frames and placement for the Unity importer.

Run:  python3 Tools/build_enemy_sprites.py   then Unity menu  One God Army > Art > Rebuild Enemy Sprites
"""
import hashlib, json, math, os
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "ArtSource", "Enemies")
OUT = os.path.join(ROOT, "Assets", "_Game", "Art", "Enemies")
META = os.path.join(SRC, "enemy_sprites.json")
PORTRAITS = os.path.join(ROOT, "Assets", "_Game", "Resources", "Characters", "Portraits")

GROUND = 33 / 256.0          # measured feet line of every standing figure (pack suggests 0.137)
SCALE = {256: 0.75, 512: 0.8}
SOURCE_PPU = {256: 150.0, 512: 300.0}   # boss sheets are drawn at 2x: normalise physical size first
PAD = 3


def cells(sheet, fw, n):
    cols = sheet.width // fw
    return [sheet.crop(((i % cols) * fw, (i // cols) * fw, (i % cols) * fw + fw, (i // cols) * fw + fw)) for i in range(n)]


def build_enemy(e):
    anims = {a["animation"]: a for a in e["animations"]}
    fw = anims["idle"]["frameWidth"]
    frames = {}
    for name, a in anims.items():
        sheet = Image.open(os.path.join(SRC, a["path"])).convert("RGBA")
        frames[name] = cells(sheet, a["frameWidth"], a["frames"])

    # one shared crop box (keeps the pivot identical across clips)
    box = None
    for fl in frames.values():
        for f in fl:
            b = f.split()[3].getbbox()
            if not b:
                continue
            box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
    ground_y = fw - GROUND * fw              # feet line (from top)
    cx = fw / 2
    # keep the pivot x centred so left/right flipping mirrors around the feet
    half = max(cx - box[0], box[2] - cx) + PAD
    x0, x1 = cx - half, cx + half
    y0 = max(0, box[1] - PAD)
    y1 = max(box[3] + PAD, ground_y + 2)
    y1 = min(fw, y1)
    crop_box = (int(math.floor(x0)), int(y0), int(math.ceil(x1)), int(y1))
    k = SCALE[fw]
    cw = max(4, int(round((crop_box[2] - crop_box[0]) * k)))
    ch = max(4, int(round((crop_box[3] - crop_box[1]) * k)))

    uniq, index, clips = [], {}, {}
    for name, fl in frames.items():
        ids = []
        for f in fl:
            c = Image.new("RGBA", (crop_box[2] - crop_box[0], crop_box[3] - crop_box[1]), (0, 0, 0, 0))
            c.paste(f.crop((max(0, crop_box[0]), crop_box[1], min(fw, crop_box[2]), crop_box[3])), (max(0, -crop_box[0]), 0))
            c = c.convert("RGBa").resize((cw, ch), Image.LANCZOS).convert("RGBA")
            h = hashlib.md5(c.tobytes()).hexdigest()
            if h not in index:
                index[h] = len(uniq)
                uniq.append(c)
            ids.append(index[h])
        a = anims[name]
        clips[name] = {"frames": ids, "fps": a["fps"], "loop": a["loop"], "impactFrame": -1 if a.get("impactFrame") is None else a["impactFrame"]}

    # pack into pages of at most 2048 x 2048 (mobile / WebGL safe); most enemies fit one page
    MAXP = 2048
    per_cols = max(1, MAXP // cw)
    per_rows = max(1, MAXP // ch)
    cap = per_cols * per_rows
    pages = [uniq[i:i + cap] for i in range(0, len(uniq), cap)]
    world_dir = os.path.join(OUT, e["worldId"])
    os.makedirs(world_dir, exist_ok=True)
    from PIL import ImageChops
    rects, atlases, sizes = [], [], []
    for pi, page in enumerate(pages):
        cols = min(per_cols, int(math.ceil(math.sqrt(len(page) * ch / cw))))
        rows = int(math.ceil(len(page) / cols))
        if rows > per_rows:
            rows = per_rows
            cols = int(math.ceil(len(page) / rows))
        W = ((cols * cw + 3) // 4) * 4
        H = ((rows * ch + 3) // 4) * 4
        atlas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for i, c in enumerate(page):
            x, y = (i % cols) * cw, (i // cols) * ch
            atlas.paste(c, (x, y))
            rects.append({"page": pi, "x": x, "y": H - y - ch})   # Unity rects are bottom-left based
        r, g, b, a = atlas.split()
        z = a.point(lambda v: 0 if v == 0 else 255)
        atlas = Image.merge("RGBA", [ImageChops.multiply(ch_, z) for ch_ in (r, g, b)] + [a])
        name = e["id"] + ("" if pi == 0 else "_p%d" % pi) + ".png"
        atlas.save(os.path.join(world_dir, name), optimize=True)
        atlases.append(f"{e['worldId']}/{name}")
        sizes.append([W, H])

    # placement in cell space (0..1, y from the bottom)
    pivot = [(cx - crop_box[0]) / (crop_box[2] - crop_box[0]), (crop_box[3] - ground_y) / (crop_box[3] - crop_box[1])]
    idle0 = frames["idle"][0].split()[3].getbbox()
    top = (crop_box[3] - idle0[1]) / (crop_box[3] - crop_box[1])   # top of the idle figure
    ppu = SOURCE_PPU[fw] * k
    sw, sh = crop_box[2] - crop_box[0], crop_box[3] - crop_box[1]
    fx = lambda x: (x - crop_box[0]) / sw
    up = lambda f: pivot[1] + f * (top - pivot[1])
    eyes = [fx((idle0[0] + idle0[2]) / 2), up(0.86)]
    muzzle = [fx(idle0[2]) - 0.06, up(0.55)]
    shadow_w = (idle0[2] - idle0[0]) * k / ppu * 0.85
    # UI portrait (used by boss screens only; normal-enemy portraits stay out of the build)
    if e["boss"]:
        pim = Image.open(os.path.join(SRC, e["portrait"])).convert("RGBA")
        pb = pim.split()[3].getbbox()
        side = max(pb[2] - pb[0], pb[3] - pb[1]) + 8
        cxp, cyp = (pb[0] + pb[2]) // 2, (pb[1] + pb[3]) // 2
        sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
        sq.paste(pim.crop((cxp - side // 2, cyp - side // 2, cxp - side // 2 + side, cyp - side // 2 + side)), (0, 0))
        sq = sq.convert("RGBa").resize((256, 256), Image.LANCZOS).convert("RGBA")
        os.makedirs(PORTRAITS, exist_ok=True)
        sq.save(os.path.join(PORTRAITS, e["id"] + ".png"), optimize=True)
    return {
        "eyes": eyes, "muzzle": muzzle, "shadowWidth": shadow_w,
        "id": e["id"], "name": e["name"], "world": e["worldId"], "boss": e["boss"], "type": e["type"], "weapon": e["weapon"],
        "relativeSize": e["relativeSize"], "atlases": atlases, "atlasSizes": sizes,
        "cell": [cw, ch], "rects": rects, "pivot": pivot, "pixelsPerUnit": ppu,
        "height": (top - pivot[1]) * ch / ppu, "clips": clips, "sourceFrames": sum(len(v) for v in frames.values()), "uniqueFrames": len(uniq),
    }


def main():
    m = json.load(open(os.path.join(SRC, "manifest.json")))
    out = []
    total_px = 0
    for e in m["enemies"]:
        r = build_enemy(e)
        total_px += sum(w * h for w, h in r["atlasSizes"])
        print(f"{r['world']:16} {r['id']:20} frames {r['sourceFrames']:3} -> {r['uniqueFrames']:3} unique  atlas {' + '.join('%dx%d' % tuple(x) for x in r['atlasSizes'])}  cell {r['cell']}  h {r['height']:.2f}u")
        out.append(r)
    json.dump({"enemies": out}, open(META, "w"), indent=1)
    print(f"{len(out)} enemies, {total_px / 1e6:.1f} M texels total")


if __name__ == "__main__":
    main()
