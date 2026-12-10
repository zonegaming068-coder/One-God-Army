#!/usr/bin/env python3
"""
Builds runtime atlases from the Hero & Effects prototype pack (ArtSource/HeroEffects, unpacked
ONE_GOD_ARMY_Hero_Effects_Pack.zip). Uses the same per-character pipeline as the enemies
(Tools/build_enemy_sprites.py): one shared crop/pivot per hero, de-duplicated frames, one atlas per hero.

  heroes  -> Assets/_Game/Art/Heroes/<god>/<god>_<id>.png      + ArtSource/HeroEffects/hero_sprites.json
             Resources/Characters/Portraits/Heroes_<god>_<id>.png (card portraits)
  effects -> Assets/_Game/Art/Fx/fx_p*.png  (shared pages, x0.75) + ArtSource/HeroEffects/fx_sprites.json
  ui      -> Assets/_Game/Art/UIAnim/ui_p*.png (shared pages, x0.75) + ArtSource/HeroEffects/ui_sprites.json

Boss Entrance / Enrage / per-mechanic specials are built by build_enemy_sprites.py (they share the
boss atlases and pivots). Run both scripts, then Unity menu One God Army > Art > Rebuild Hero + Effects Sprites.
"""
import hashlib, importlib.util, json, math, os
from PIL import Image, ImageChops

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "ArtSource", "HeroEffects")
ART = os.path.join(ROOT, "Assets", "_Game", "Art")

spec = importlib.util.spec_from_file_location("enemy_builder", os.path.join(ROOT, "Tools", "build_enemy_sprites.py"))
eb = importlib.util.module_from_spec(spec)
spec.loader.exec_module(eb)


def heroes(m):
    if os.environ.get("SKIP_HEROES"):
        return
    out = []
    for h in m["heroes"]:
        god = h["god"].lower()
        e = dict(h, id=f"{god}_{h['id']}", worldId=god, boss=False)
        r = eb.build_enemy(e, src=SRC, out_dir=os.path.join(ART, "Heroes"), portrait_key=f"Heroes_{god}_{h['id']}",
                           rename={"hover": "walk"}, scale={256: 0.75, 512: 0.6})
        r["god"] = god
        r["hover"] = any(a["animation"] == "hover" for a in h["animations"])
        print(f"hero {r['id']:28} {r['sourceFrames']:3} -> {r['uniqueFrames']:3} frames  atlas {' + '.join('%dx%d' % tuple(x) for x in r['atlasSizes'])}  h {r['height']:.2f}u")
        out.append(r)
    json.dump({"enemies": out}, open(os.path.join(SRC, "hero_sprites.json"), "w"), indent=1)


def sheets(entries, out_dir, prefix, scale, meta, whiten=False):
    """Pack many short sheets (VFX / UI) into shared pages. Each sheet keeps the frame centre as pivot
    (crop is symmetric around it), so effects can be centred or ground-anchored in code."""
    os.makedirs(out_dir, exist_ok=True)
    items, uniq, index = [], [], {}
    for e in entries:
        im = Image.open(os.path.join(SRC, e["path"])).convert("RGBA")
        fw = e["frameWidth"]
        fl = eb.cells(im, fw, e["frames"])
        box = None
        for f in fl:
            b = f.split()[3].getbbox()
            if b:
                box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
        c = fw / 2
        hx = max(c - box[0], box[2] - c) + 2
        hy = max(c - box[1], box[3] - c) + 2
        cb = (int(c - hx), int(c - hy), int(math.ceil(c + hx)), int(math.ceil(c + hy)))
        cw, ch = max(4, round((cb[2] - cb[0]) * scale)), max(4, round((cb[3] - cb[1]) * scale))
        ids = []
        for f in fl:
            fr = Image.new("RGBA", (cb[2] - cb[0], cb[3] - cb[1]), (0, 0, 0, 0))
            fr.paste(f.crop((max(0, cb[0]), max(0, cb[1]), min(fw, cb[2]), min(fw, cb[3]))), (max(0, -cb[0]), max(0, -cb[1])))
            fr = fr.convert("RGBa").resize((cw, ch), Image.LANCZOS).convert("RGBA")
            if whiten:
                # The pack's VFX reuse three hues for every element (burn and heal are both gold). White masks are
                # tinted per element / status at runtime instead (Assets/_Game/Scripts/Art/SheetFx.cs).
                a = fr.split()[3]
                fr = Image.merge("RGBA", [Image.new("L", fr.size, 255)] * 3 + [a])
            key = hashlib.md5(fr.tobytes()).hexdigest()
            if key not in index:
                index[key] = len(uniq)
                uniq.append(fr)
            ids.append(index[key])
        key = os.path.splitext(os.path.basename(e["path"]))[0]
        items.append({"key": key, "name": e["name"], "frames": ids, "fps": e["fps"], "loop": e["loop"],
                      "frameWorld": fw / 150.0,  # full source frame in world units at 150 px/unit (same as characters)
                      "groundPivot": e["pivot"][1], "ppu": 150.0 * scale})
    # shelf-pack the unique frames into 2048 pages (tallest first)
    order = sorted(range(len(uniq)), key=lambda i: -uniq[i].height)
    MAXP = 2048
    pages, place = [[]], {}
    x = y = shelf = 0
    for i in order:
        w, h = uniq[i].size
        if x + w > MAXP:
            x, y, shelf = 0, y + shelf, 0
        if y + h > MAXP:
            pages.append([])
            x = y = shelf = 0
        pages[-1].append((i, x, y))
        place[i] = (len(pages) - 1, x, y)
        x += w + 2
        shelf = max(shelf, h + 2)
    rects = [None] * len(uniq)
    files = []
    for pi, page in enumerate(pages):
        W = ((max(px + uniq[i].width for i, px, py in page) + 3) // 4) * 4
        H = ((max(py + uniq[i].height for i, px, py in page) + 3) // 4) * 4
        atlas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for i, px, py in page:
            atlas.paste(uniq[i], (px, py))
            rects[i] = {"page": pi, "x": px, "y": H - py - uniq[i].height, "w": uniq[i].width, "h": uniq[i].height}
        r, g, b, a = atlas.split()
        z = a.point(lambda v: 0 if v == 0 else 255)
        atlas = Image.merge("RGBA", [ImageChops.multiply(c_, z) for c_ in (r, g, b)] + [a])
        name = f"{prefix}_p{pi}.png"
        atlas.save(os.path.join(out_dir, name), optimize=True)
        files.append(name)
        print(f"{prefix} page {pi}: {W}x{H}")
    json.dump({"atlases": files, "rects": rects, "sheets": items}, open(os.path.join(SRC, meta), "w"), indent=1)
    print(f"{prefix}: {len(items)} sheets, {sum(len(i['frames']) for i in items)} frames -> {len(uniq)} unique")


def main():
    m = json.load(open(os.path.join(SRC, "manifest.json")))
    heroes(m)
    sheets(m["effects"], os.path.join(ART, "Fx"), "fx", 0.75, "fx_sprites.json", whiten=True)
    sheets(m["ui"], os.path.join(ART, "UIAnim"), "ui", 0.75, "ui_sprites.json")


if __name__ == "__main__":
    main()
