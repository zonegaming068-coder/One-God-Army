#!/usr/bin/env python3
"""Put painted characters (ArtSource/Painted/<id>.json from CharacterBaker) into the hero or enemy sprite json.
Usage: merge_painted.py heroes|enemies <id> [<id> ...]"""
import json, sys
target = {'heroes': 'ArtSource/HeroEffects/hero_sprites.json', 'enemies': 'ArtSource/Enemies/enemy_sprites.json'}[sys.argv[1]]
meta = json.load(open(target))
by_id = {e['id']: e for e in meta['enemies']}
for pid in sys.argv[2:]:
    p = json.load(open(f'ArtSource/Painted/{pid}.json'))
    e = by_id[pid]
    for k in ('atlases', 'atlasSizes', 'cell', 'rects', 'pivot', 'pixelsPerUnit', 'height', 'eyes', 'muzzle', 'shadowWidth', 'clips', 'painted'):
        e[k] = p[k]
    e['sourceFrames'] = e['uniqueFrames'] = len(p['rects'])
    print('merged', pid, len(p['rects']), 'frames')
json.dump(meta, open(target, 'w'), indent=1)
