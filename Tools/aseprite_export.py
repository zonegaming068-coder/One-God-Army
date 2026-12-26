#!/usr/bin/env python3
"""Minimal .aseprite reader (no Aseprite needed): composites the visible layers of every frame and writes
one horizontal strip PNG per tag (<out>/<Tag>.png) plus tags.json with frame counts and durations.
Supports RGBA / grayscale / indexed sprites, raw / linked / zlib cels, normal blending.
Run:  python3 Tools/aseprite_export.py <file.aseprite> <out dir>"""
import json, os, struct, sys, zlib
from PIL import Image


def read(path):
    d = open(path, "rb").read()
    size, magic, nframes, W, H, depth, flags, speed = struct.unpack_from("<IHHHHHIH", d, 0)
    assert magic == 0xA5E0, "not an aseprite file"
    transparent = d[28]
    pos = 128
    layers, palette, tags, frames = [], [(0, 0, 0, 0)] * 256, [], []
    for fi in range(nframes):
        fbytes, fmagic, old_chunks, duration = struct.unpack_from("<IHHH", d, pos)
        new_chunks = struct.unpack_from("<I", d, pos + 12)[0]
        n = new_chunks or old_chunks
        p = pos + 16
        cels = {}
        for _ in range(n):
            csize, ctype = struct.unpack_from("<IH", d, p)
            c = p + 6
            if ctype == 0x2004:
                lflags, ltype, child, _, _, blend, opacity = struct.unpack_from("<HHHHHHB", d, c)
                nl = struct.unpack_from("<H", d, c + 16)[0]
                name = d[c + 18:c + 18 + nl].decode("utf8", "replace")
                layers.append({"name": name, "visible": bool(lflags & 1), "type": ltype, "opacity": opacity, "child": child})
            elif ctype == 0x2019:
                psize, first, last = struct.unpack_from("<III", d, c)
                q = c + 20
                if len(palette) < psize:
                    palette += [(0, 0, 0, 0)] * (psize - len(palette))
                for i in range(first, last + 1):
                    pf, r, g, b, a = struct.unpack_from("<HBBBB", d, q)
                    q += 6
                    if pf & 1:
                        q += 2 + struct.unpack_from("<H", d, q)[0]
                    palette[i] = (r, g, b, a)
            elif ctype == 0x2018:
                nt = struct.unpack_from("<H", d, c)[0]
                q = c + 10
                for _ in range(nt):
                    fr, to = struct.unpack_from("<HH", d, q)
                    nl = struct.unpack_from("<H", d, q + 17)[0]
                    tags.append({"name": d[q + 19:q + 19 + nl].decode("utf8", "replace"), "from": fr, "to": to})
                    q += 19 + nl
            elif ctype == 0x2005:
                li, x, y, op, ct = struct.unpack_from("<HhhBH", d, c)
                q = c + 16
                if ct == 1:
                    cels[li] = ("link", struct.unpack_from("<H", d, q)[0])
                elif ct in (0, 2):
                    w, h = struct.unpack_from("<HH", d, q)
                    raw = d[q + 4:p + csize]
                    if ct == 2:
                        raw = zlib.decompress(raw)
                    cels[li] = ("img", x, y, op, w, h, raw)
            p += csize
        frames.append({"duration": duration, "cels": cels})
        pos += fbytes
    bpp = depth // 8

    def to_img(w, h, raw):
        if depth == 32:
            return Image.frombytes("RGBA", (w, h), raw[:w * h * 4])
        if depth == 16:
            g = Image.frombytes("LA", (w, h), raw[:w * h * 2])
            return g.convert("RGBA")
        im = Image.new("RGBA", (w, h))
        px = [(0, 0, 0, 0) if v == transparent else palette[v] for v in raw[:w * h]]
        im.putdata(px)
        return im

    # visibility includes hidden parent groups
    vis = []
    stack = []
    for l in layers:
        stack = stack[:l["child"]]
        v = l["visible"] and all(stack)
        vis.append(v)
        stack.append(l["visible"])
    out = []
    for fi, f in enumerate(frames):
        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for li, l in enumerate(layers):
            if l["type"] != 0 or not vis[li] or li not in f["cels"]:
                continue
            cel = f["cels"][li]
            if cel[0] == "link":
                cel = frames[cel[1]]["cels"][li]
            _, x, y, op, w, h, raw = cel
            im = to_img(w, h, raw)
            a = op * l["opacity"] / 65025.0
            if a < 1:
                im.putalpha(im.getchannel("A").point(lambda v: int(v * a)))
            layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            layer.paste(im, (x, y))
            canvas = Image.alpha_composite(canvas, layer)
        out.append(canvas)
    return W, H, out, [f["duration"] for f in frames], tags, layers


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    W, H, imgs, durs, tags, layers = read(src)
    print("size", W, H, "frames", len(imgs), "layers", [(l["name"], l["visible"]) for l in layers])
    # some files store every tag's "to" as the last frame: end each tag where the next one starts
    tags = sorted(tags, key=lambda t: t["from"])
    for i, t in enumerate(tags):
        if i + 1 < len(tags) and t["to"] >= tags[i + 1]["from"]:
            t["to"] = tags[i + 1]["from"] - 1
    if not tags:
        tags = [{"name": "All", "from": 0, "to": len(imgs) - 1}]
    meta = {}
    for t in tags:
        fr = list(range(t["from"], t["to"] + 1))
        strip = Image.new("RGBA", (W * len(fr), H), (0, 0, 0, 0))
        for i, f in enumerate(fr):
            strip.paste(imgs[f], (i * W, 0))
        strip.save(os.path.join(dst, t["name"].replace(" ", "_") + ".png"))
        meta[t["name"]] = {"frames": len(fr), "durations": [durs[f] for f in fr]}
        print(t["name"], len(fr), [durs[f] for f in fr][:4])
    json.dump({"size": [W, H], "tags": meta}, open(os.path.join(dst, "tags.json"), "w"), indent=1)
