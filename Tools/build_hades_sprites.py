#!/usr/bin/env python3
"""
Builds the runtime atlases for the approved Hades Final Asset Pack (ArtSource/HadesFinal, the unpacked
ONE_GOD_ARMY_Hades_Final_Asset_Pack.zip). Only Sprites/ is read; Source/ GIFs and References/ videos
stay outside Assets (the selection video is copied to StreamingAssets by this script, nothing else).

  god clips -> Assets/_Game/Art/Characters/Hades/Hades_IdleA.png  (idle frames 0,2,4..238)
               Assets/_Game/Art/Characters/Hades/Hades_IdleB.png  (idle frames 1,3,5..239)
               Assets/_Game/Art/Characters/Hades/Hades_Clips1/2.png (Attack .. Revive)
  vfx       -> Assets/_Game/Art/Fx/Hades/Hades_Vfx.png
  portrait  -> Assets/_Game/Art/UI/Gods/Hades_Selection.png (768x1024)
  video     -> Assets/StreamingAssets/Video/Hades_Selection_Souls.mp4
  metadata  -> ArtSource/HadesFinal/hades_sprites.json  (read by the Unity HadesAssetBuilder)

Rules from the pack (manifest.json / INTEGRATION_PROMPT.txt):
  * 384x384 cells, 4 columns, row-major. Exact frame counts, FPS and the shared ground pivot.
  * No per-frame trimming or re-centering. Each clip gets ONE crop box (the union of its frames) and the
    pivot is recomputed from the same source point, so every frame keeps its authored position.
  * Idle is split by frame parity so the optional lightweight mode (30 fps, even frames only) never
    loads the odd page.

Source repairs (documented in DEVELOPMENT_STATUS.md):
  * Faint alpha noise (alpha < 4, invisible but bilinear-bleeds into haze) is cleared.
  * Ultimate was drawn ~10% smaller than every other clip (measured from the non-soul body silhouette:
    250 px vs 277-290 px); it is scaled 1.10 around the feet so Idle -> Ultimate -> Idle does not pop.
  * SpecialAttack and Revive sit 6-10 px right of Idle (lower-body centroid); shifted back to Idle.
"""
import json, math, os, shutil, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "ArtSource", "HadesFinal")
ART = os.path.join(ROOT, "Assets", "_Game", "Art")
CELL = 384
PX, PY = 192.0, CELL * (1 - 0.08854166666666667)  # manifest ground pivot, top-down pixel coords (192, 350)
SCALE = 0.58          # 384 cell -> ~223 px; Hades body ~165 px tall on screen-res atlases
VFX_SCALE = {"SoulDrainProjectile": 0.5}
VFX_DEFAULT_SCALE = 0.58
PAGE_W = 2048
MAX_H = 2048

# clip-level repairs: (scale about the feet, dx, dy) in source pixels
FIX = {"Ultimate": (1.10, -6, 0), "SpecialAttack": (1.0, -6, 0), "Revive": (1.0, -10, 0)}

GOD_CLIPS = ["Idle", "Walk", "Attack", "Hit", "Death", "Victory", "Summon", "Ultimate", "SpecialAttack", "Revive"]
VFX_CLIPS = ["SoulDrainProjectile", "SpectralHandsRise", "SpectralHandsSlam", "MinionSkeletonSpawn", "MinionFogReveal"]


def frames(m, clip):
    c = m["clips"][clip]
    out = []
    for s in c["sheets"]:
        im = Image.open(os.path.join(SRC, s["path"])).convert("RGBA")
        cols = m.get("columns", 4)
        for i in range(s["frame_count"]):
            x, y = (i % cols) * CELL, (i // cols) * CELL
            out.append(im.crop((x, y, x + CELL, y + CELL)))
    assert len(out) == c["frame_count"], (clip, len(out))
    return out


def clean(f):
    r, g, b, a = f.split()
    a = a.point(lambda v: 0 if v < 4 else v)
    return Image.merge("RGBA", (r, g, b, a))


def fix(f, clip):
    if clip not in FIX:
        return f
    s, dx, dy = FIX[clip]
    big = Image.new("RGBA", (CELL * 2, CELL * 2), (0, 0, 0, 0))
    big.paste(f, (CELL // 2, CELL // 2))
    # output(x,y) samples input at ((x - cx - dx)/s + cx, ...), centre = feet (in the padded canvas)
    cx, cy = PX + CELL // 2, PY + CELL // 2
    a = 1 / s
    out = big.transform(big.size, Image.AFFINE, (a, 0, cx - (cx + dx) * a, 0, a, cy - (cy + dy) * a), resample=Image.BICUBIC)
    return out  # padded canvas (768x768), origin shifted by CELL//2


def union_box(fl):
    box = None
    for f in fl:
        b = f.split()[3].getbbox()
        if b:
            box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
    return box


def prepare(m, clip, scale, pivot_src):
    """Returns (scaled frames, cell w/h, pivot normalized bottom-left)."""
    fl = [clean(f) for f in frames(m, clip)]
    off = 0
    if clip in FIX:
        fl = [fix(f, clip) for f in fl]
        off = CELL // 2
    box = union_box(fl) or (0, 0, 1, 1)
    px, py = pivot_src[0] + off, pivot_src[1] + off
    # crop size snapped so the scaled cell is an integer and the pivot stays exact
    x0, y0 = box[0] - 2, box[1] - 2
    w = math.ceil((box[2] + 2 - x0) * scale) / scale
    h = math.ceil((box[3] + 2 - y0) * scale) / scale
    cw, ch = int(round(w * scale)), int(round(h * scale))
    out = []
    for f in fl:
        c = f.transform((cw, ch), Image.AFFINE, (1 / scale, 0, x0, 0, 1 / scale, y0), resample=Image.BICUBIC)
        out.append(c)
    pivot = ((px - x0) / w, (y0 + h - py) / h)
    return out, cw, ch, pivot, (x0 - off, y0 - off, w, h)


class Page:
    def __init__(self, name):
        self.name, self.items, self.x, self.y, self.row_h, self.w, self.h = name, [], 0, 0, 0, 0, 0

    def fits(self, cw, ch, n):
        x, y, rh = self.x, self.y, self.row_h
        for _ in range(n):
            if x + cw > PAGE_W:
                x, y, rh = 0, y + rh, 0
            x, rh = x + cw, max(rh, ch)
        return y + rh <= MAX_H

    def add(self, img):
        cw, ch = img.size
        if self.x + cw > PAGE_W:
            self.x, self.y, self.row_h = 0, self.y + self.row_h, 0
        pos = (self.x, self.y)
        self.items.append((img, pos))
        self.x += cw
        self.row_h = max(self.row_h, ch)
        self.w = max(self.w, self.x)
        self.h = max(self.h, self.y + self.row_h)
        return pos

    def save(self, path):
        W = (self.w + 3) // 4 * 4
        H = (self.h + 3) // 4 * 4
        im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for img, pos in self.items:
            im.paste(img, pos)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        im.save(path, optimize=True)
        return W, H


def build_set(m, clips, pages_plan, out_dir, scale_of, pivot_of):
    """pages_plan: list of (page name, [(clip, frame filter or None)])."""
    meta, sizes = {}, {}
    for pname, plan in pages_plan:
        page = Page(pname)
        for clip, sel in plan:
            fl, cw, ch, pivot, crop = prepare(m, clip, scale_of(clip), pivot_of(clip))
            idx = list(range(len(fl))) if sel is None else sel
            mc = m["clips"][clip]
            e = meta.setdefault(clip, {
                "frames": [None] * len(fl), "fps": mc["fps"], "loop": bool(mc.get("loop", False)),
                "cell": [cw, ch], "pivot": [round(pivot[0], 5), round(pivot[1], 5)],
                "events": mc.get("suggested_events_zero_based", {}), "scale": scale_of(clip),
                "sourceCrop": [round(v, 2) for v in crop],
            })
            for i in idx:
                x, y = page.add(fl[i])
                e["frames"][i] = {"page": pname, "x": x, "y": y, "w": cw, "h": ch}
        W, H = page.save(os.path.join(out_dir, pname + ".png"))
        # Unity rects are bottom-left based
        for clip, e in meta.items():
            for fr in e["frames"]:
                if fr and fr["page"] == pname and "uy" not in fr:
                    fr["uy"] = H - fr["y"] - fr["h"]
        sizes[pname] = [W, H]
        print(f"  page {pname}: {W}x{H}  ({len(page.items)} frames)")
    for clip, e in meta.items():
        assert all(f is not None for f in e["frames"]), clip
    return meta, sizes


def main():
    m = json.load(open(os.path.join(SRC, "manifest.json")))
    char_dir = os.path.join(ART, "Characters", "Hades")
    vfx_dir = os.path.join(ART, "Fx", "Hades")
    idle_n = m["clips"]["Idle"]["frame_count"]

    print("Hades god clips")
    god_plan = [
        ("Hades_IdleA", [("Idle", list(range(0, idle_n, 2)))]),
        ("Hades_IdleB", [("Idle", list(range(1, idle_n, 2)))]),
        ("Hades_Clips1", [(c, None) for c in ["Walk", "Attack", "Hit", "Death", "Victory"]]),
        ("Hades_Clips2", [(c, None) for c in ["Summon", "Ultimate", "SpecialAttack", "Revive"]]),
    ]
    god, god_pages = build_set(m, GOD_CLIPS, god_plan, char_dir, lambda c: SCALE, lambda c: (PX, PY))

    print("Hades VFX")
    def vpivot(c):
        p = m["clips"][c].get("pivot_normalized_bottom_left", [0.5, 0.5])
        return (p[0] * CELL, CELL * (1 - p[1]))
    vfx, vfx_pages = build_set(m, VFX_CLIPS, [("Hades_Vfx", [(c, None) for c in VFX_CLIPS])], vfx_dir,
                               lambda c: VFX_SCALE.get(c, VFX_DEFAULT_SCALE), vpivot)

    # selection portrait (opaque) + selection video
    ui = os.path.join(ART, "UI", "Gods")
    os.makedirs(ui, exist_ok=True)
    p = Image.open(os.path.join(SRC, m["selection"]["portrait"])).convert("RGB")
    p.resize((768, 1024), Image.LANCZOS).save(os.path.join(ui, "Hades_Selection.png"), optimize=True)
    sa = os.path.join(ROOT, "Assets", "StreamingAssets", "Video")
    os.makedirs(sa, exist_ok=True)
    shutil.copyfile(os.path.join(SRC, m["selection"]["animation"]), os.path.join(sa, "Hades_Selection_Souls.mp4"))

    json.dump({"sourcePixelsPerUnit": 128, "sourceCell": CELL, "god": god, "godPages": god_pages, "vfx": vfx, "vfxPages": vfx_pages,
               "selection": {"portrait": "Assets/_Game/Art/UI/Gods/Hades_Selection.png", "video": "Video/Hades_Selection_Souls.mp4",
                             "fps": m["selection"]["fps"], "frames": m["selection"]["frame_count"]}},
              open(os.path.join(SRC, "hades_sprites.json"), "w"), indent=1)
    for c, e in god.items():
        print(f"  {c:14} {len(e['frames']):3} f @{e['fps']}fps cell {e['cell']} pivot {e['pivot']}")
    for c, e in vfx.items():
        print(f"  {c:20} {len(e['frames']):3} f @{e['fps']}fps cell {e['cell']} pivot {e['pivot']}")


if __name__ == "__main__":
    main()
