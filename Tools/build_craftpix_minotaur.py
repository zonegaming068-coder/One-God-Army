#!/usr/bin/env python3
"""Replaces the Minotaur King boss art with the CraftPix free Minotaur (ArtSource/CraftPix/Minotaur).
Converts the 128 px strips into the enemy pack layout (512 px boss cells, 4 columns, feet on the pack's
ground line), runs the normal enemy atlas builder for this one boss and updates enemy_sprites.json.
Then in Unity: OneGodArmy.Editor.EnemyAssetBuilder.BuildOnly("minotaur_king")."""
import json, os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_enemy_sprites as B

SRC = os.path.join(B.ROOT, "ArtSource", "CraftPix", "Minotaur")
GRID = os.path.join(SRC, "grid")
FW, K = 512, 4                      # 128 px source x4 (nearest: keeps the pixel art crisp)
FEET = FW - B.GROUND * FW           # pack ground line from the top
CX = 58.5                           # idle figure centre in the 128 px source

def strip(name):
    s = Image.open(os.path.join(SRC, name + ".png")).convert("RGBA")
    return [s.crop((i * 128, 0, i * 128 + 128, 128)) for i in range(s.width // 128)]

def grid(frames, out):
    cols = 4
    rows = (len(frames) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * FW, rows * FW), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        big = f.resize((128 * K, 128 * K), Image.NEAREST)
        x = int(FW / 2 - CX * K) + (i % cols) * FW
        y = int(FEET - 128 * K) + (i // cols) * FW
        sheet.alpha_composite(big, (x, y)) if x >= 0 and y >= 0 else sheet.paste(big, (x, y), big)
    sheet.save(os.path.join(GRID, out + ".png"))
    return len(frames)

os.makedirs(GRID, exist_ok=True)
idle, walk, attack, hurt, dead = (strip(n) for n in ("Idle", "Walk", "Attack", "Hurt", "Dead"))
clips = {
    "idle": (idle, 10, True, None), "walk": (walk, 12, True, None), "attack": (attack, 10, False, 3),
    "hit": (hurt, 12, False, None), "death": (dead, 8, False, None), "special": (attack, 7, False, 3),
    "entrance": (idle[:6], 8, False, None), "enrage": (attack[:3] + attack[:3], 10, False, None),
    "special_ground_slam": (attack, 7, False, 3), "special_charge": (walk, 18, False, 6),
}
anims = []
for name, (fr, fps, loop, imp) in clips.items():
    n = grid(fr, name)
    anims.append({"animation": name, "path": "grid/%s.png" % name, "frames": n, "frameWidth": FW, "frameHeight": FW, "fps": fps, "loop": loop, "impactFrame": imp})
# portrait: idle frame upscaled on a square
p = idle[0].resize((512, 512), Image.NEAREST)
p.save(os.path.join(GRID, "portrait.png"))

m = json.load(open(os.path.join(B.SRC, "manifest.json")))
e = dict([x for x in m["enemies"] if x["id"] == "minotaur_king"][0])
e["portrait"] = "grid/portrait.png"
e["animations"] = [a for a in anims if not a["animation"].startswith("special_") and a["animation"] not in ("entrance", "enrage")]
extra = [dict(a, _abs=os.path.join(SRC, a["path"])) for a in anims if a["animation"].startswith("special_") or a["animation"] in ("entrance", "enrage")]
r = B.build_enemy(e, src=SRC, extra=extra, scale={FW: 0.5})
meta = json.load(open(B.META))
meta["enemies"] = [r if x["id"] == "minotaur_king" else x for x in meta["enemies"]]
json.dump(meta, open(B.META, "w"), indent=1)
print("minotaur_king", r["cell"], "unique", r["uniqueFrames"], "height %.2f" % r["height"], r["atlasSizes"])
