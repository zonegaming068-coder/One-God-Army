# PVFX Foundry 1.4

453 pixel-art visual effects for games across 23 families: holy healing and
support buffs, dungeon traps and hazards, action and fighting-game combat juice,
platformer movement, boss telegraphs and AoE indicators, RPG emotes, cozy
crafting and gathering, loot beams and UI feedback, dark fantasy and necromancy,
impacts, slashes, explosions, fire, ice, lightning, holy and shadow magic,
nature, water, wind, smoke, status auras, complete 8-element spell chains,
sci-fi weapons and gadgets, and seamlessly tiling weather and ambient overlays.
Every effect ships in two style tiers and two sheet layouts, with exact frame
metadata.

You do not need Pixel VFX Studio to use this pack. Open `CATALOG.html` in any
browser to visually browse every effect, toggle Lit/Strict and review grounds,
preview shipped colour variants, and copy exact file paths completely offline.

## What is new in 1.4

- **100 new effects** across 1 brand-new family (`hazards`) and 11 expanded
  families, growing the library from 353 to **453 effects** across 23 families:
  - **Holy, Healing, Buffs & Support (+36):** 16 new `holy` effects (healing
    circle, healing rain, revive pillar, angelic wings, consecrated ground,
    cleanse wave, aegis ward, prayer motes, sacred bell ring, paladin aura,
    light orb heal, blessing beam, smite chain, radiant burst, divine shield
    break, spirit mend), 6 druid healing effects in `nature` (rejuvenation
    vines, healing spring, fairy motes, herbal poultice, lotus bloom, barkskin
    ward), 8 support/buff loops in `status` (invincible shimmer, mana regen,
    shielded orbit, lifesteal orb, taunt aura, fortify armor, stealth cloak,
    reflect barrier), and 6 recovery UI flashes in `ui` (potion drink, HP/MP
    restore flashes, shield gain, debuff cleanse, revive heart).
  - **Dungeon Traps & Hazards (`hazards`, +24 new family):** spike trap pop,
    poison gas vent, flame jet vent, frost jet vent, laser tripwire, bear trap
    snap, sawblade sparks, acid pool bubble, lava geyser, cursed floor rune,
    falling stalactite dust, explosive fuse, pressure plate click, arrow slit
    fire, electric floor pad, steam pipe leak, ice slick shimmer, tar pit
    bubble, crumbling tile dust, pendulum whoosh, boulder roll dust, thorny
    briar snap, alarm beacon, and poison dart puff.
  - **Action & Fighting Game Combat Juice (+28):** 14 new `melee` effects
    (X-slash, blade beam slash, weapon charge glint, heavy cleave, flurry
    strikes, kick arc, ground uppercut wave, dual claw rend, lance charge cone,
    whirlwind cyclone slash, backstab flash, palm strike burst, pommel stun,
    iaijutsu sheathe flash), 12 new `impacts` (perfect parry flash, guard crush
    shatter, counter hit burst, launcher burst, wall bounce slam, floor bounce
    shock, armor break shards, stagger flash, heavy punch ring, clash sparks,
    knockout blast, elemental resist plink), and 2 fighting `telegraphs`
    (unblockable flash, super flash ring).
  - **Thin-Family & Tileable Polish (+12):** `water` (+3: healing wave, water
    prison bubble, frost mist spray), `lightning` (+3: overcharge aura, EMP
    shock ring, volt step trail), `ice` (+2: cryo crystal ring, glacial lance
    burst), and 4 seamlessly tileable overlays in `ambient` (`cherry-petals`,
    `starfield-twinkle`, `spores-drift` xy-tileable; `heat-haze` x-tileable).
- **Offline visual `CATALOG.html`:** open `CATALOG.html` at the root of the zip
  to browse all 453 effects and 207 variants offline with search, family filters,
  "New in 1.4" filter, Lit/Strict toggle, and instant file path copy.
- **207 colour variants across 52 effects** (+64 new variants across 16 new
  effects: druid/mana/rose/crimson healing palettes, fighting parry/slash
  variants, and hazard colours).
- **Web Studio v2 & Live Demos (`pvfx.deimos.studio`):** 100% knob coverage
  across all 453 effects, projectile flight knobs (`launchFlash`, `groundShadow`,
  `trail`), catalogue-first taxonomy discovery, Pack Cart batch export, and 5
  playable miniature game demos at `https://pvfx.deimos.studio/demos` (including
  the new Sanctuary & Traps showcase).

## Two style tiers

- `lit`: full colour with additive light and translucent volumes. Glows, smoke,
  and heat haze keep soft alpha. Use it for most modern pixel-art games.
- `strict`: a limited palette, banded light, and binary alpha: every pixel is
  either fully opaque or fully transparent. Use it for strict palettes, GIF
  output, or engines without alpha blending.

## What is included

- 453 effects (294 one-shots, 159 seamless loops), 7,866 frames per tier.
- 207 colour variants of 52 of those effects.
- 2,640 transparent PNG sprite sheets: for each effect or variant and each tier,
  one fixed grid sheet and one trimmed packed sheet.
- A JSON manifest beside every sheet with frame order, exact durations, pivots,
  visible and trim bounds, sheet placements, and per-frame pixel hashes.
- `pack.json`, an index of every effect with its name, description, tags, size,
  timing, loop flag, release or hit time, and variants.
- `CATALOG.html`, a zero-CDN offline visual browser at the root of the pack.
- Drop-in CC0 importer scripts under `importers/godot4/` and `importers/unity/`.
- Earlier sheets for reworked effects under `legacy/1.2.0/` and `legacy/1.0.0/`,
  plus the 0.10.0 release's 44 effects unchanged under `legacy/0.10.0/`.

## Fastest import

Open `CATALOG.html` to pick your effects, then use the bundled
`importers/godot4/pvfx_import.gd` or `importers/unity/PvfxImporter.cs` script,
or slice `effects/<family>/<effect>/lit/grid/sprite-sheet.png` into cells of
the effect's `source_size` (8 columns, row-major, nearest-neighbour filtering,
stop at the declared frame count). See `IMPORTING.md` for details and
`FORMAT.md` for the pack contract.

## License

The rendered sprite sheets, bundled metadata, importer scripts, `CATALOG.html`,
and documents are dedicated to the public domain under CC0 1.0 Universal.
Commercial games (including Steam and console releases) are 100% allowed with
no attribution required. If you would like to credit the pack, a suggested line
is:

> VFX from PVFX Foundry by Studio Deimos

The dedication does not cover Pixel VFX Studio software, effect program source,
or product marks, none of which are included. See `LICENSE.txt` for the exact
scope and legal text, and `THIRD_PARTY_NOTICES.txt` for credits.

## Support & Feedback

Tell us on the itch.io page (`https://nerijs.itch.io/pvfx-foundry`) what your
game needs next. If Foundry helps your project, you can support free updates on
Ko-fi (`https://ko-fi.com/nerijs`) or wishlist our cozy voxel workshop game
**Tinkerpatch** on Steam (`https://store.steampowered.com/app/2507320/Tinkerpatch/`).
