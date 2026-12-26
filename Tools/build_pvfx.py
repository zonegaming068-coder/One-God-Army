#!/usr/bin/env python3
"""Packs the chosen PVFX Foundry effects (CC0, ArtSource/PVFX/effects/<family>/<effect>/lit/grid) into
Assets/_Game/Art/Fx/pvfx_p*.png and writes ArtSource/PVFX/pvfx_sprites.json for the Unity importer
(One God Army/Art/Rebuild PVFX Sheets). Each entry replaces the Hero & Effects sheet with the same key:
full-colour pixel art, so the game plays it untinted with alpha blending.

Run:  python3 Tools/build_pvfx.py [path to the unzipped pack, to (re)copy the chosen sources]"""
import hashlib, json, os, shutil, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "ArtSource", "PVFX")
OUT = os.path.join(ROOT, "Assets", "_Game", "Art", "Fx")
PPU = 100.0
FILL = 1.1        # the canvas is drawn this much smaller than the requested size (pixel effects fill their canvas)
PAGE = 2048

# game key -> PVFX effect id
MAP = {
    "thunderbolt": "lightning/lightning-strike",
    "wrath_of_olympus": "lightning/thunderclap",
    "grasp_of_the_dead": "shadow/shadow-tendrils",
    "army_of_the_damned": "shadow/necro-summon-circle",
    "tidal_wave": "water/tidal-wave",
    "maelstrom": "water/whirlpool",
    "physical_impact": "impacts/hit-spark",
    "lightning_impact": "projectiles/lightning-bolt-impact",
    "death_impact": "shadow/shadow-burst",
    "water_impact": "projectiles/water-bolt-impact",
    "fire_impact": "projectiles/fireball-impact",
    "curse_impact": "shadow/void-implosion",
    "arrow": "projectiles/arrow-flight",
    "lightning_projectile": "projectiles/lightning-bolt-flight",
    "orb": "projectiles/arcane-bolt-flight",
    "bone": "projectiles/bone-spear-flight",
    "water_jet": "projectiles/water-bolt-flight",
    "fireball": "projectiles/fireball-flight",
    "burn": "status/burning-aura",
    "freeze": "status/frozen-chill",
    "poison": "status/poisoned",
    "stun": "status/stun-stars",
    "curse": "shadow/doom-mark",
    "shield": "holy/shield-bubble",
    "heal": "holy/holy-heal",
    "haste": "status/haste",
    # new keys
    "boss_roar": "telegraphs/boss-roar-wave",
    "enrage_flare": "telegraphs/enrage-flare",
    "ground_slam": "impacts/ground-slam",
    "death_poof": "impacts/death-poof",
    "crit_hit": "impacts/crit-hit",
}


def main():
    if len(sys.argv) > 1:
        for eid in set(MAP.values()):
            d = os.path.join(SRC, "effects", eid, "lit", "grid")
            os.makedirs(d, exist_ok=True)
            for f in ("sprite-sheet.png", "manifest.json"):
                shutil.copy(os.path.join(sys.argv[1], "effects", eid, "lit", "grid", f), d)
        for f in ("LICENSE.txt", "THIRD_PARTY_NOTICES.txt", "README.md"):
            shutil.copy(os.path.join(sys.argv[1], f), SRC)

    frames, index, sheets = [], {}, []
    for key, eid in MAP.items():
        d = os.path.join(SRC, "effects", eid, "lit", "grid")
        m = json.load(open(os.path.join(d, "manifest.json")))
        sheet = Image.open(os.path.join(d, "sprite-sheet.png")).convert("RGBA")
        W, H = m["source_size"]
        ids, ms = [], []
        for fr in m["frames"]:
            s = fr["sheet"]
            cell = sheet.crop((s["x"], s["y"], s["x"] + W, s["y"] + H))
            bb = cell.getchannel("A").getbbox() or (W // 2, H // 2, W // 2 + 1, H // 2 + 1)
            img = cell.crop(bb)
            h = hashlib.md5(img.tobytes() + repr(bb).encode()).hexdigest()
            if h not in index:
                index[h] = len(frames)
                # pivot: canvas centre, relative to the trimmed rect (Unity: y from the bottom)
                px = (W / 2 - bb[0]) / img.width
                py = (bb[3] - H / 2) / img.height
                frames.append({"img": img, "px": px, "py": py})
            ids.append(index[h])
            ms.append(fr["duration"]["numerator_ms"] / fr["duration"]["denominator"])
        fps = 1000.0 / (sum(ms) / len(ms))
        sheets.append({"key": key, "name": m["program"], "frames": ids, "fps": round(fps, 2), "loop": False,
                       "frameWorld": round(max(W, H) / PPU * FILL, 4), "ppu": PPU})

    # shelf packing, tallest first, 1 px padding
    order = sorted(range(len(frames)), key=lambda i: -frames[i]["img"].height)
    pages, rects = [], [None] * len(frames)
    x = y = shelf = 0
    page = None
    for i in order:
        im = frames[i]["img"]
        w, h = im.width + 2, im.height + 2
        if page is None or x + w > PAGE:
            x, y, shelf = 0, y + shelf, 0
        if page is None or y + h > PAGE:
            page = Image.new("RGBA", (PAGE, PAGE), (0, 0, 0, 0))
            pages.append(page)
            x = y = shelf = 0
        page.paste(im, (x + 1, y + 1))
        rects[i] = {"page": len(pages) - 1, "x": x + 1, "y": y + 1, "w": im.width, "h": im.height}
        x += w
        shelf = max(shelf, h)
    # crop the last page to a power of two that fits
    used = max(r["y"] + r["h"] for r in rects if r["page"] == len(pages) - 1) + 1
    hh = 64
    while hh < used:
        hh *= 2
    pages[-1] = pages[-1].crop((0, 0, PAGE, hh))
    names = []
    for p, im in enumerate(pages):
        n = "pvfx_p%d.png" % p
        im.save(os.path.join(OUT, n), optimize=True)
        names.append(n)
        H = im.height
        for r in rects:
            if r["page"] == p:
                r["y"] = H - r["y"] - r["h"]  # Unity rects are bottom-left based
    for r, f in zip(rects, frames):
        r["px"], r["py"] = round(f["px"], 5), round(f["py"], 5)
    json.dump({"atlases": names, "rects": rects, "sheets": sheets}, open(os.path.join(SRC, "pvfx_sprites.json"), "w"), indent=1)
    print(len(sheets), "sheets,", len(frames), "unique frames,", ["%dx%d" % i.size for i in pages])


if __name__ == "__main__":
    main()
