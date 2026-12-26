#!/usr/bin/env python3
"""Replaces a boss's art with a free sprite pack (strips of square frames, one PNG per animation).
Converts the strips into the enemy pack layout (512 px boss cells, 4 columns, feet on the pack's ground
line), runs the normal enemy atlas builder for that one boss and updates enemy_sprites.json.

Run:  python3 Tools/build_free_boss.py <boss_id>
Then rebuild ONLY that boss in Unity (PrepareImporter / SliceAtlases / BuildEnemy with the existing
Character_Base placeholders). The full 'Rebuild Enemy Sprites' menu recreates Character_Base and
would break the hero override controllers."""
import json, os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_enemy_sprites as B

FW = 512
# src: folder under ArtSource; fs: source frame size; k: integer upscale (nearest); cx/feet: figure centre
# and feet line in the source frame; ppu: physical size (lower = bigger); clips: name -> (file, frames slice, fps, loop, impact)
BOSSES = {
    "minotaur_king": dict(src="CraftPix/Minotaur", fs=128, k=4, cx=58.5, feet=128, ppu=300, clips={
        "idle": ("Idle", None, 10, True, None), "walk": ("Walk", None, 12, True, None),
        "attack": ("Attack", None, 10, False, 3), "hit": ("Hurt", None, 12, False, None),
        "death": ("Dead", None, 8, False, None), "special": ("Attack", None, 7, False, 3),
        "entrance": ("Idle", slice(0, 6), 8, False, None), "enrage": ("Attack", [0, 1, 2, 0, 1, 2], 10, False, None),
        "special_ground_slam": ("Attack", None, 7, False, 3), "special_charge": ("Walk", None, 18, False, 6)}),
    # one sheet, one row per clip (file "Sheet#row:count"); faces left in the source, so mirrored
    "chaos_primordial": dict(src="Free/NightBorne", fs=80, k=4, cx=37, feet=64, ppu=125, mirror=True, bright=1.6, clips={
        "idle": ("NightBorne#0:9", None, 10, True, None), "walk": ("NightBorne#1:6", None, 12, True, None),
        "attack": ("NightBorne#2:12", None, 14, False, 9), "hit": ("NightBorne#3:5", None, 14, False, None),
        "death": ("NightBorne#4:23", None, 14, False, None), "special": ("NightBorne#2:12", None, 11, False, 9),
        "entrance": ("NightBorne#1:6", [0, 1, 2, 3, 4, 5, 0, 1], 12, False, None), "enrage": ("NightBorne#2:12", [2, 3, 4, 5, 6, 7, 8], 10, False, None),
        "special_ground_slam": ("NightBorne#2:12", None, 11, False, 9), "special_summon": ("NightBorne#0:9", None, 12, False, 4),
        "special_volley": ("NightBorne#2:12", None, 14, False, 9), "special_time_stop": ("NightBorne#2:12", None, 9, False, 9)}),
    # 256x192 cells, one clip over two rows ("Sheet#row:count,row:count"); cells are padded to squares
    "kraken": dict(src="Free/SharkWarrior", fs=256, fh=192, k=2, cx=113, feet=233, ppu=190, clips={
        "idle": ("Role1#0:4,1:1", None, 8, True, None), "walk": ("Role1#2:4,3:2", None, 10, True, None),
        "attack": ("Role1#4:4,5:2", None, 10, False, 2), "hit": ("Role1#6:1,7:2", None, 10, False, None),
        "death": ("Role1#8:4,9:3", None, 9, False, None), "special": ("Role1#4:4,5:2", None, 8, False, 2),
        "entrance": ("Role1#6:4,7:2", None, 9, False, None),
        "special_ground_slam": ("Role1#6:4,7:2", None, 10, False, 4), "special_summon": ("Role1#0:4,1:1", None, 8, False, 3),
        "special_regeneration": ("Role1#0:4,1:1", None, 6, False, 3)}),
    # strips exported from Ice_Wraith.aseprite by Tools/aseprite_export.py (80x64 cells)
    "frost_jotun": dict(src="Free/IceWraith/strips", fs=80, fh=64, k=4, cx=32, feet=68, ppu=125, clips={
        "idle": ("Idle", None, 7, True, None), "walk": ("Move", None, 10, True, None),
        "attack": ("Attack", None, 10, False, 4), "hit": ("Hurt", None, 12, False, None),
        "death": ("Death", None, 9, False, None), "special": ("Attack", None, 8, False, 4),
        "entrance": ("Move", None, 10, False, None), "enrage": ("Hurt", [7, 6, 5, 4, 3, 2, 1, 0], 10, False, None),
        "special_ground_slam": ("Attack", None, 8, False, 4), "special_volley": ("Attack", None, 12, False, 4)}),
    # 100 px grids, row-major ("file@count" = first count cells)
    "kronos": dict(src="Free/UndeadExecutioner", fs=100, k=4, cx=46, feet=84, ppu=200, clips={
        "idle": ("idle2@8", None, 8, True, None), "walk": ("idle@4", [0, 1, 2, 3], 8, True, None),
        "attack": ("attacking@13", None, 14, False, 3), "hit": ("summon@5", [1, 0], 10, False, None),
        "death": ("death@18", None, 12, False, None), "special": ("skill1@12", None, 12, False, 7),
        "entrance": ("summon@5", None, 8, False, None), "enrage": ("skill1@12", [4, 5, 6, 7, 8, 9], 10, False, None),
        "special_summon": ("summon@5", None, 8, False, 3), "special_volley": ("attacking@13", None, 14, False, 3),
        "special_time_stop": ("skill1@12", None, 10, False, 7)}),
    # CraftPix knight; loose strips evened out by Tools/split_loose_strip.py into 128x100 cells
    "fallen_titan": dict(src="CraftPix/FallenKnight/strips", fs=128, fh=100, k=4, cx=64, feet=96, ppu=200, clips={
        "idle": ("Idle", None, 6, True, None), "walk": ("Walk", None, 10, True, None),
        "attack": ("Attack_1", None, 10, False, 2), "hit": ("Hurt", None, 10, False, None),
        "death": ("Dead", None, 8, False, None), "special": ("Attack_3", None, 9, False, 2),
        "entrance": ("Run", None, 12, False, None), "enrage": ("Defend", None, 8, False, None),
        "special_ground_slam": ("Attack_2", None, 8, False, 2), "special_summon": ("Defend", None, 7, False, 3)}),
    # 48 px pixel mummy
    "sphinx_pharaoh": dict(src="Free/Mummy", fs=48, k=8, cx=31, feet=48, ppu=370, clips={
        "idle": ("Mummy_idle", None, 6, True, None), "walk": ("Mummy_walk", None, 9, True, None),
        "attack": ("Mummy_attack", None, 10, False, 3), "hit": ("Mummy_hurt", None, 10, False, None),
        "death": ("Mummy_death", None, 8, False, None), "special": ("Mummy_attack", None, 8, False, 3),
        "entrance": ("Mummy_walk", None, 9, False, None), "special_summon": ("Mummy_idle", None, 5, False, 2),
        "special_volley": ("Mummy_attack", None, 12, False, 3), "special_regeneration": ("Mummy_idle", None, 4, False, None)}),
    "cerberus": dict(src="CraftPix/EvilWizard2", fs=250, k=2, cx=128, feet=167, ppu=120, clips={
        "idle": ("Idle", None, 10, True, None), "walk": ("Run", None, 12, True, None),
        "attack": ("Attack1", None, 12, False, 4), "hit": ("Take_hit", None, 12, False, None),
        "death": ("Death", None, 9, False, None), "special": ("Attack2", None, 10, False, 5),
        "entrance": ("Fall", [0, 1, 0, 1], 8, False, None), "enrage": ("Attack2", [0, 1, 2, 3, 2, 1], 10, False, None),
        "special_charge": ("Run", None, 18, False, 4), "special_volley": ("Attack1", None, 12, False, 4)}),
}


def main(bid):
    c = BOSSES[bid]
    src = os.path.join(B.ROOT, "ArtSource", c["src"])
    grid_dir = os.path.join(src, "grid")
    os.makedirs(grid_dir, exist_ok=True)
    fs, k = c["fs"], c["k"]
    feet_y = FW - B.GROUND * FW
    cx = fs - c["cx"] if c.get("mirror") else c["cx"]
    ox, oy = int(FW / 2 - cx * k), int(feet_y - c["feet"] * k)

    fh = c.get("fh", fs)

    def strip(name):
        rows = [(0, None)]
        grid_n = None
        if "@" in name:
            name, grid_n = name.split("@")
            grid_n = int(grid_n)
        if "#" in name:
            name, rc = name.split("#")
            rows = [tuple(int(x) for x in part.split(":")) for part in rc.split(",")]
        s = Image.open(os.path.join(src, name + ".png")).convert("RGBA")
        fr = []
        if grid_n:
            cols = s.width // fs
            rows = []
            fr = [s.crop((i % cols * fs, i // cols * fh, i % cols * fs + fs, i // cols * fh + fh)) for i in range(grid_n)]
        for row, count in rows:
            for i in range(count or s.width // fs):
                cell = s.crop((i * fs, row * fh, i * fs + fs, row * fh + fh))
                if fh != fs:  # pad to a square, figure at the bottom
                    sq = Image.new("RGBA", (fs, fs), (0, 0, 0, 0))
                    sq.paste(cell, (0, fs - fh))
                    cell = sq
                fr.append(cell)
        if c.get("bright"):  # lift very dark art so it reads on the dark arenas
            from PIL import ImageEnhance
            fr = [Image.merge("RGBA", (*ImageEnhance.Brightness(f.convert("RGB")).enhance(c["bright"]).split(), f.getchannel("A"))) for f in fr]
        return [f.transpose(Image.FLIP_LEFT_RIGHT) for f in fr] if c.get("mirror") else fr

    def grid(frames, out):
        cols, rows = 4, (len(frames) + 3) // 4
        sheet = Image.new("RGBA", (cols * FW, rows * FW), (0, 0, 0, 0))
        for i, f in enumerate(frames):
            big = f.resize((fs * k, fs * k), Image.NEAREST)
            cell = Image.new("RGBA", (FW, FW), (0, 0, 0, 0))
            cell.paste(big, (ox, oy), big)
            sheet.paste(cell, ((i % cols) * FW, (i // cols) * FW))
        sheet.save(os.path.join(grid_dir, out + ".png"))

    anims, cache = [], {}
    for name, (file, sel, fps, loop, imp) in c["clips"].items():
        fr = cache.setdefault(file, strip(file))
        fr = fr if sel is None else (fr[sel] if isinstance(sel, slice) else [fr[i] for i in sel])
        grid(fr, name)
        anims.append({"animation": name, "path": "grid/%s.png" % name, "frames": len(fr), "frameWidth": FW, "frameHeight": FW, "fps": fps, "loop": loop, "impactFrame": imp})
    cache[c["clips"]["idle"][0]][0].resize((512, 512), Image.NEAREST).save(os.path.join(grid_dir, "portrait.png"))

    m = json.load(open(os.path.join(B.SRC, "manifest.json")))
    e = dict([x for x in m["enemies"] if x["id"] == bid][0])
    e["portrait"] = "grid/portrait.png"
    base = ("idle", "walk", "attack", "hit", "death", "special")
    e["animations"] = [a for a in anims if a["animation"] in base]
    extra = [dict(a, _abs=os.path.join(src, a["path"])) for a in anims if a["animation"] not in base]
    B.SOURCE_PPU = {**B.SOURCE_PPU, FW: c["ppu"]}
    r = B.build_enemy(e, src=src, extra=extra, scale={FW: 0.5})
    meta = json.load(open(B.META))
    meta["enemies"] = [r if x["id"] == bid else x for x in meta["enemies"]]
    json.dump(meta, open(B.META, "w"), indent=1)
    print(bid, r["cell"], "unique", r["uniqueFrames"], "height %.2f" % r["height"], r["atlasSizes"], r["atlases"])


if __name__ == "__main__":
    main(sys.argv[1])
