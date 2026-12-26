# One God Army: development status

Branch: `claude/one-god-army-v1` · Unity 6000.6.12f1 (URP 2D)

## 2026-12-14: Divine Audio Update

Full report: `AUDIO_REPORT.md`. Not committed yet.

**Assets.** 166 sound events with 494 clips, plus 14 music tracks, in `Assets/_Game/Audio/Resources/OGA_Audio`. All
were generated in advance with ElevenLabs: 9,494 of 40,000 credits on the Starter plan, commercial use allowed. The
game makes no API calls at runtime and contains no keys.

**Code** (`Assets/_Game/Scripts/Audio`). `AudioManager.cs` (voices, music, ducking), `Sfx.cs` (what gameplay code
calls), `AudioEventLibrary.cs` (settings per event), `CombatAudio.cs` (picks the sound for a unit or boss).

**Hooks.** Battle, bosses, gods, chests and menus. They fire on gameplay events, never every frame.

**Tests.** 0 compile errors. Play Mode runs with Zeus, Hades and Poseidon gave no audio warnings or exceptions.

**Open.** Listen to the mix by ear. Make a WebGL build. Optionally add an AudioMixer asset. The countdown, equipment
and blessing reroll sounds wait for those features.

## 2026-12-24: Equal capacity, merge abilities, short Endless, "one more try"

- **Army Capacity:** every hero takes one place whatever its rarity (`BattleManager.CapacityCost`); the cost badge on
  cards is gone and the "army full" message says to merge twins.
- **Merges teach abilities** (`Battle/MergePowers.cs`): 2 stars add a second ability (the hero's own second ability,
  or a role skill such as Shield Bash, Sweeping Blow, Barbed Shots), 3 stars add a Divine power by role (Divine Aegis,
  Whirlwind, Explosive Volley, Arc Surge, Blessed Light, Guardian Ward, Death Mark, Call of the Dead). A 1-star hero now
  has only its main ability. The merge shows "NEW: <name>" over the hero and a toast; the hero card lists both.
- **Less health for the god's units:** card heroes 85% (`heroHealth`), temporary summons 42% of the copied hero
  instead of 60% (`summonHealth`).
- **Shorter Endless:** faster squads and growth, and a wave that lasts over 32 s (62 s with a boss) makes the enemies
  more furious every second ("THE HORDE GROWS FURIOUS"). The ENDLESS button opens a start list once the record allows:
  wave 1 or checkpoints 11, 21, 31... (open 5 waves after them). A checkpoint start gets the skipped waves' Battle XP,
  a ready army, full mana and Ultimate and 8 calm seconds. A run from the furthest checkpoint lasts about 5 to 10 min.
- **"One more try":** after a defeat the result shows how many waves are left to the record (or the new record), the
  wave reached in campaign and Tower, and the XP to the next god level; the orange button starts the same battle again.
- **Balance:** retuned once with everything in. See the 2026-12-24 section of `BALANCE_REPORT.md`.
- Tests: `RuleTests.RunAll()` 56 of 56 pass. WebGL build checked in a phone-sized browser (no console errors) and the
  defeat screen and Endless start list checked in the Editor.

## 2026-12-14: Divine Progression Update, Phase 1 (combat rebalance)

Measured results and remaining problems: `BALANCE_REPORT.md`.

**Where things are.** All tuning values: `Data/BalanceConfig.cs` (inside `GameConfig.asset`). Rules: `Battle/
BattleManager.Progression.cs` (Battle Level, Ultimate charge, Army Capacity, modifiers, special enemies),
`Battle/BattleProgress.cs` (XP), `Battle/EndlessDirector.cs` (Endless waves, formations, modifiers),
`Battle/BlessingState.cs` (ranks). HUD: `UI/BattleHudProgress.cs`. Combat Power: `Meta/CombatPower.cs`.

**Endless.** Modifiers at waves 5 Blood Moon, 10 Mana Curse, 15 Divine Silence, 20 Undead Legion, 25 Titan Invasion,
30 Apocalypse, then rotating combinations. Special enemies with icons: elite, shielded, healer, wounding (anti-heal),
mana drainer, infiltrator, undying. Bosses call reinforcements at 66% and 33% health.

**Future systems: interfaces only** (`Meta/FutureSystems.cs`): equipment, talents, god evolution, Divine Temple,
content unlocks, rewarded ads. Nothing is registered, every bonus is 0, no ad SDK.

**Saves.** Version 2. Old saves load with everything kept; the old Endless record moves to `endlessBestWaveLegacy`
(shown as "old rules") because the two are not comparable.

**Content edits.** After changing `DefaultContent.cs` or config defaults run One God Army > Update Content Assets In
Place. It keeps GUIDs and references.

**Testing tools** (Editor and development builds only): `Simulation/BattleSimulator.cs`, `BattleBot.cs`, `RuleTests.cs`.

## 2026-12-11: Hades Final Asset Pack (approved dark-haired 2D cartoon Hades)

Source: `ONE_GOD_ARMY_Hades_Final_Asset_Pack.zip` (manifest.json, README.md, VALIDATION.json: unity_tested false,
source_artifacts_may_remain true; INTEGRATION_PROMPT.txt read first). Unpacked to `ArtSource/HadesFinal/` (outside
Assets). Only `Sprites/` is processed; `Source/` GIFs, `PREVIEW.jpg`, the idle MP4/WebM and `Hades_Model.png` are
not imported. The one runtime video is the approved selection loop, copied to
`StreamingAssets/Video/Hades_Selection_Souls.mp4` (484 KB). No white-haired variant exists or is used; no second Hades.

**Pipeline.** `Tools/build_hades_sprites.py` -> `Art/Characters/Hades/*.png`, `Art/Fx/Hades/Hades_Vfx.png`,
`Art/UI/Gods/Hades_Selection.png`, `ArtSource/HadesFinal/hades_sprites.json`; then One God Army > Art > Rebuild Hades
Sprites + Animator (`Editor/HadesAssetBuilder.cs`). Sprite Multiple, alpha is transparency, no mipmaps, full-rect,
no per-frame trimming or re-centering: each clip has one crop box (union of its frames) and the pivot is recomputed
from the pack's ground pivot (0.5, 0.0885), so every frame keeps its authored position. 384 px cells packed at x0.58
(1 source px = 1/128 world unit, same scale as Zeus). Mirroring stays flipX (CharacterView facing).
Compression: CompressedHQ crunched; Android/iOS ASTC 6x6; WebGL DXT5 crunched (portrait DXT1 crunched).

**Clips (manifest counts / FPS / events).** Idle 240 @ 60 fps loop (approved idle, untouched), Walk 16 @ 12 loop,
Attack 16 @ 12 (cast frame 6 = Impact), Hit 12 @ 15, Death 16 @ 10 holds its last frame, Victory 16 @ 10 holds,
Summon 16 @ 12 (spawn_cast 7), Ultimate 16 @ 12 (cast 8), SpecialAttack 16 @ 12 (cast 6), Revive 16 @ 12 (heal 7).
`Hades.controller`: hard cuts only (no blending, no ghosting); Attack / Hit / casts return to Idle (or Walk);
Death from Any State, leaves only on the Reset trigger (a real revive), never on an animation event.

**Source repairs.** Faint alpha noise (< 4/255) cleared on all frames (up to 11k haze pixels per Death frame).
Ultimate was drawn ~10 % smaller than every other clip (body silhouette 250 px vs 277-290 px): scaled x1.10 about the
feet. SpecialAttack and Revive stood 6-10 px right of Idle: shifted back. Idle loop seam (frame 239 -> 0) differs no
more than a normal frame step (1.44 vs 1.07 mean px difference).

**Gameplay hooks (stats, cooldowns, damage, heals, mana and rewards unchanged; each still applied once):**
- Soul Drain (god attack): the old orb's single hit (same DealDamage + on-hit effects) resolves on the cast frame,
  then the pooled SoulDrainProjectile flies FROM the enemy TO Hades' hand. The art points left; it is rotated so its
  head leads along enemy -> hand, its length follows the distance, it follows both endpoints, and thins and fades
  (later source frames + scale + alpha).
- Grasp of the Dead: SpecialAttack plays; on its cast frame SpectralHandsRise spawns at the targeted cluster (world
  VFX, not attached to Hades), holds its raised frame, then SpectralHandsSlam; the existing damage / stun / poison /
  curse land on the slam's ground impact (frame 4); the hands then sink and return to the pool.
- Universal minion spawn: every hero or summon fighting for Hades (cards, Soul Reap skeletons, Army of the Damned)
  gets ground crack -> unarmoured skeleton -> dense fog; on the fully hidden frame (19) the skeleton becomes the real
  hero, MinionFogReveal thins over it and the hero continues in its own Idle / Walk / Hover. The unit is created once
  (one mana charge) but stays hidden, untargetable and inactive (`Unit.spawning`, counted for army limits) until the
  swap, then waits 0.5 s inside the thinning fog. Fog scales to the hero's height / width; x1.3 taller for flyers.
- Summon: Hades plays Summon when a card is played. Army of the Damned: Ultimate plays and the existing ultimate
  (6 empowered summons, drain, heal) fires on its cast frame; the drain uses Soul Drain souls (max 10).
- Revive: the existing GodRevive blessing (50 % HP, "IMMORTALITY!") plays Revive as a standing heal; no corpse /
  get-up transition is needed because the system never puts Hades into Death first.
- Victory: plays on battle victory and holds. Death: holds its last frame (no fade) until the battle ends.

**God Selection / Upgrade (same Gods page).** `Resources/Characters/Hades_Selection` (GodSelectionArt) shows the
realistic Epic Fantasy portrait; `GodSelectionVideo` layers the approved 60 fps loop (only the souls move: measured,
5.8 % of pixels change, Hades and background static; loop seam 0.35 mean px) once the VideoPlayer has produced a
frame. Missing / blocked / failing video keeps the static portrait. Browsing the page does not load battle atlases.
Zeus keeps his own portrait path.

**Memory / lightweight mode.** Pages: IdleA 1940x2040 (even idle frames), IdleB 1940x2040 (odd), Clips1 2036x1216,
Clips2 2032x1132, Vfx 2000x948. VRAM in a Hades battle: WebGL DXT5 ~14.7 MB, ASTC 6x6 ~6.5 MB (editor reports BC7
x2). `GodArtQuality.Lite` (auto under 3 GB RAM; PlayerPrefs `oga_god_idle` 1 = full, 2 = lite) loads
`Hades_Lite_AnimSet`: idle 120 frames @ 30 fps, IdleB never loads (-4 MB). Only the selected god's set is loaded
(checked: no Zeus textures resident in a Hades battle).

**Tests run in Play Mode (2026-12-11).**
- All 10 god clips via the Animator: Idle 240 frames loops, Walk loops, Attack -> Idle 0.95 s (fitted to attack
  speed), Hit -> Idle 0.80 s, special / summon / ultimate / revive -> Idle 1.35 s, Victory and Death hold frame 15.
- Soul Drain direction in a live battle: art head axis vs enemy->hand dot = 1.000; head approaches the hand.
- Grasp of the Dead: slam impact frame shown at 119.376 s, damage at 119.409 s (same frame window), 3 targets hit.
- All 10 Hades heroes spawned at once: skeleton -> fog -> hero for each; fog frame 19 and the 10 reveals on the same
  frame; mana unchanged by SpawnHero; card summon charged once (8.4 -> 6.4, cost 2); no extra units.
- GodRevive: lethal hit -> alive at 50 %, Revive clip playing. Defeat: Death frame 15 held, alpha 1.
- Titan Hunt vs Cerberus (Hades, top-6 deck): victory, Victory pose held; allied Cerberus and boss Cerberus separate.
- Army of the Damned: Ultimate clip, 6 minions through the fog spawn. Lite mode: Hades_Lite_AnimSet, IdleB unloaded.
- Selection: video playing (frame 209/240, 60 fps, looping); forced missing file -> static portrait kept.
- Zeus regression battle: Zeus_AnimSet, no FrameFx, no fog spawn. Console: no errors except the VideoPlayer "Cannot read file" raised on purpose by the missing-file fallback test.

**Remaining defects / not done.**
- A full WebGL player build was not run here (module installed). VideoPlayer URL playback from StreamingAssets is the
  supported WebGL path, and the static fallback covers autoplay / codec refusals, but verify in the CrazyGames build.
- Walk is never shown in battle because gods do not move; it is wired and tested via the Animator only.
- Soul Drain damage now lands when the soul is torn out (cast frame) instead of when the old orb arrived (~0.3 s
  later); the amount and effects are identical.
- Summoned heroes reach the field 1.58 s later than before (skeleton + fog); the god's summon gesture plays in parallel.
- Army of the Damned keeps its original green smoke / flash next to the purple pack art (preserved existing effects).
- Evolution thumbnails on the Gods page and the HUD portrait still use the cartoon idle (only the main selection
  portrait uses the fantasy art).
- Pack notes remain true: some generated frames vary slightly in apparent scale inside a clip (left as authored).

## 2026-12-10: Hero & Effects prototype pack (30 heroes, boss additions, VFX, UI animations)

Source: `ONE_GOD_ARMY_Hero_Effects_Pack.zip` (manifest.json, VALIDATION.json: 325 sheets, no errors, unityTested false;
README.md, INTEGRATION_PROMPT.txt read first). Raw pack kept in `ArtSource/HeroEffects/` (not in builds).

**Heroes (30: Zeus, Hades, Poseidon).** Pack ids map 1:1 to existing hero ids via `<god>_<id>` (e.g. `hades_cerberus`,
`poseidon_kraken`), so allied heroes never collide with the Cerberus / Kraken bosses (`Enemies/cerberus`, `Enemies/kraken`).
Only `VisualSpec.animSet = "Heroes/<god>_<id>"` was added (DefaultContent + the 30 hero assets); names, rarities, stats,
roles, abilities, upgrades and decks are untouched. Future gods' heroes keep their procedural rigs and stay locked.
Zeus (the god) keeps his approved art and controller.
- `Tools/build_hero_effects_sprites.py`: per hero one shared crop/pivot (pack pivot 0.137 = feet) for all 7 clips,
  duplicate frames removed (58 -> 37-43 unique), one atlas per hero (<= 2048 pages), 512 px heroes at x0.6.
  Hover heroes (Storm Eagle, Storm Dragon, Divine Phoenix, Undead Dragon) use their hover clip as the locomotion loop.
- Clips at the manifest's frame counts / fps (no frame duplication; clips run at 60 fps sampling): Idle 8@8 loop,
  Walk/Hover 8@12 loop, Attack 10@12 (impact frame 5), Hit 6@15, Death 8@10 holds its last frame, Spawn 6@12,
  Ability 12@12 (impact frame 6).
- One shared `Art/Characters/Character_Base.controller` (Idle, Walk, Attack, Hit, Special, Death, Spawn, Ability,
  Entrance, Enrage, Mech_*) with an override controller per hero / enemy; hard cuts, no blending (no ghosting).
- Gameplay sync: the ability roll moved to the start of the swing; a proc swing plays the Ability clip and its damage
  resolves once on the clip's impact frame (same `pendingImpact` path as attacks). Abilities that fire on every
  attack (abilityEvery 0, e.g. Thunder Mage) keep the attack clip. Spawn clip holds the hero in place until it ends.
  Sprite heroes now show merge stars (2/3-star badge + scale); gods still do not merge.
- Card/menu portraits: `Resources/Characters/Portraits/Heroes_<god>_<id>.png` (enemy portraits renamed `Enemies_<id>`).
- Menus: One God Army > Art > Rebuild Hero + Effects Sprites / Remove Hero Sprites (use procedural rigs).

**Boss additions.** Only clips for mechanics each boss really has were imported (read from the world assets), plus
Entrance for all 8 and Enrage only for bosses with the Enrage mechanic (Kraken and Sphinx have none). They share each
boss atlas and pivot. Entrance plays when the boss reaches the field (it holds still for it); Enrage plays at the
existing < 40 % HP trigger; each mechanic plays its own clip with the impact frame fitted to the mechanic's existing
timing (slam 0.8 s, charge 0.5 s). Mechanics, damage and enemy assets are otherwise unchanged.

**VFX (35 sheets).** `Art/Fx/fx_p0.png` (one 2048x452 page, 30 unique frames) + `Resources/Sheets/FxSheets`.
Pooled player `SheetFx` (max 96 live, oldest recycled, per-unit throttles), layered over the existing effects:
god abilities (Thunderbolt, Wrath of Olympus, Grasp of the Dead, Army of the Damned, Tidal Wave, Maelstrom), god-specific
spawn portals, all 8 projectile styles (animated layer on the pooled projectiles), elemental impacts, statuses (burn,
freeze, poison, stun, curse, haste) on first application, heal, shield, merge, 2-star / 3-star and the 3-star gold aura.

**UI animations (16 sheets).** `Art/UIAnim/ui_p0.png` + `Resources/Sheets/UISheets`, played by `UIFx` on its own
overlay canvas (never blocks input): chest opening by best rarity, blessing card reveal, victory / defeat banner,
player level-up, hero upgrade, god level-up, flying coins / crystals into the counters, boss arrival and wave banners,
menu <-> battle transition. Reward, upgrade and navigation logic is unchanged.

**Optimization.** Per-hero / per-enemy atlases load only when that unit is used (measured in a Zeus battle: 2 hero +
3 enemy atlases resident, 15.9 MB of art textures). Textures: no mipmaps, FullRect, ASTC 6x6 on Android/iOS,
DXT5 crunched on WebGL (heroes/bosses capped at 1024 on WebGL), effects/UI in single shared pages.

**Tested in Play Mode (2026-12-10).** All 30 heroes x 7 states (gallery captures per god); all 8 bosses: Entrance,
Enrage (where present) and every imported mechanic clip; live Zeus campaign 1-3 (victory, merges to 3 stars, abilities),
Hades vs Cerberus (enrage at 40 %, mechanics), Poseidon vs Kraken (no enrage, as designed); blessing, wave, result,
chest and transition UI. Damage: at most one resolve per swing (pending impact is cleared before it runs); impact events
without a live target deal nothing. Console: no errors (only the old CS0414 / UAC1001 warnings).

**Known defects / not done.**
- Pack quality: the boss Enrage and all six special sheets are byte-identical per boss (idle pose + gold ring); only
  Entrance differs. The game tints them per mechanic with VFX, but the poses do not change.
- The pack VFX reuse three colours for every element (burn and heal were both gold); they were converted to white
  masks and tinted per element at runtime. Shapes are generic rings / bolts.
- UI sheets are generic: blank banner panels (stretched behind the text), only two chest colours (gold, purple) for
  five rarities. The game's own chest art is replaced by the sheet only for the opening moment.
- Hero sprites are procedural prototypes (simple shapes; e.g. hydras and krakens read as birds/quadrupeds).
- A full WebGL build was not run in this session (module installed; switching the target reimports every texture).
  Memory was checked in Play Mode only.
- Hero summons created by abilities (necromancer, Army of the Damned) still use procedural rigs (they are not pack heroes).

## 2026-12-10: 48 enemies prototype art pack

Source: `ONE_GOD_ARMY_All_48_Enemies.zip` (ONE_GOD_ARMY_Enemies_v1). Read first: manifest.json, README.md,
VALIDATION.json, INTEGRATION_PROMPT.txt. The raw pack is kept in `ArtSource/Enemies/` (outside Assets: not in builds;
ROSTER_PREVIEW.jpg, JSON docs and the 40 normal-enemy portraits never reach the runtime).

**Mapping.** All 48 manifest entries match the existing definitions exactly (40 `EnemySpec.id`s plus the 8 world
bosses by display name; checked by script). Only `VisualSpec.animSet = "Enemies/<id>"` was added to the
WorldDefinition assets (and to `DefaultContent` so regenerated content keeps it). Stats, AI, weapons, attack styles,
projectiles, spawn logic, relative sizes, world progression and save data are unchanged. Zeus was not touched
(his AnimSet, controller and textures are unchanged; new code paths are gated by per-set flags whose defaults keep
Zeus as before).

**Pipeline (replaceable art).**
1. `python3 Tools/build_enemy_sprites.py` reads the pack, slices only populated cells (4 cols, row-major from the
   top-left; Hit has 6 of 8 cells), crops every frame of an enemy to ONE shared box so the ground pivot is identical
   in all clips, scales (normal 256 px frames x0.75, boss 512 px frames x0.8, never upscaled), removes duplicate
   frames (1,920 cells -> 1,420 unique) and packs one atlas per enemy (pages capped at 2048) into
   `Assets/_Game/Art/Enemies/<world>/<id>.png`, plus `ArtSource/Enemies/enemy_sprites.json`. 126 M source texels -> 52 M.
2. Unity menu **One God Army > Art > Rebuild Enemy Sprites + Animators** (`Editor/EnemyAssetBuilder.cs`):
   sprite import (Multiple, FullRect, custom ground pivot, no mips, clamp), compression (ASTC 6x6 mobile,
   DXT5 Crunched WebGL; normal atlases max 1024, boss atlases 2048 mobile / 1024 WebGL; standalone crunched HQ),
   one shared `Art/Enemies/Animations/Enemy_Base.controller` + an AnimatorOverrideController per enemy (clips are
   sub-assets), and `Resources/Characters/Enemies/<id>_AnimSet.asset` per enemy. Boss UI portraits (8, 256 px) go to
   `Resources/Characters/Portraits/`.
3. **One God Army > Art > Remove Enemy Sprites** clears the links: every enemy falls back to the procedural rig.
   New art later = new PNGs/manifest, run both steps; no gameplay code changes.

**Scale.** Pixels-per-unit 112.5 for 256 px sheets and 240 for 512 px boss sheets (the pack's 2x boss drawing is
normalised first), then the existing `VisualSpec.size` (= the pack's relativeSize) is applied exactly once
(`SpriteAnimSet.referenceSize = 1`). A size-1 enemy is ~1.2 units tall (procedural rig was 1.15), bosses 2.3-3.5 units.

**Animator.** States Idle, Walk (loops), Attack, Hit, Special (one-shots) and Death. Transitions are hard cuts
(0 s, no blending/ghosting). Idle <-> Walk on the `Moving` bool (driven by the existing AI `moving` flag; flyers use
Walk as flight); Attack/Hit/Special exit at the end of the clip to Walk or Idle depending on `Moving`. Death is an
Any State transition (top priority, never re-enters), plays once and holds its last frame (DeathEnd event), then the
existing fade/corpse removal runs. Source rates are kept (idle 8, walk 12, attack 12, hit 15, death 10, special 12 fps)
in 60 fps-rendered clips; nothing is resampled to fake 60 fps animation.

**Gameplay sync.** Attack damage is deferred to the clip's `Impact` event on the manifest's impact frame 3 (same
mechanism as Zeus: one impact per swing; an unfinished swing resolves when the next starts, so damage is never lost or
doubled). Ranged/projectile/beam enemies launch on that frame with the existing projectile code. Bosses play
**Special** for every mechanic (slam, summon, charge, barrage, regenerate, time stop); for Ground Slam the clip is
stretched so its impact frame lands on the slam's existing 0.8 s damage timing. While a special plays, a normal
attack resolves immediately without cutting the special. Hit reactions only on heavy hits, never before an attack's
impact frame, never during a special, 2.2 s cooldown.

**Facing.** The art faces right; enemies flip by the rig's x scale toward their target (this also mirrors the muzzle
and head anchors, so projectiles leave from the correct side), matching how the game already flips units.

**Tests run (Play Mode, 1080x1920 Game view).**
- All 40 normal enemies spawned per world in Idle / Walk / Attack / Hit / Death rows: correct art, pivots, sizes,
  transparency and flips (screens: `Screenshots/gal0..7.png`).
- All 8 bosses stepped through Walk, the 12-frame Special, Attack, Hit and Death (held last frame).
- Live Titan Hunt (Minotaur King): 1 Impact per attack at normalised time 0.44 (frame 3), Special impact events on
  every mechanic, Walk -> Idle -> Attack/Hit/Special transitions as expected.
- Live campaign battle (Asgard 1-4): 637 impacts matched the attack counter, 5 swings superseded by the next swing and
  resolved without double damage. Titan Hunt Kraken battle and Olympus campaign ran to the end.
- Titan Hunt menu shows the boss portraits (no battle atlases loaded in menus).
- Console: no errors; only the earlier CS0414 / UAC1001 warnings and Unity AI Toolkit login notices.

**Known limits / review before production.** Prototype art (programmatic, simpler than Zeus); several enemies share
rig templates; specials are visual (the existing mechanics keep their own VFX/damage); figures are three-quarter
views, so some look sideways when walking down the screen; bow/projectile alignment comes from a generic muzzle
point (idle box right edge, mid height). Per-enemy atlases load with their world through Resources; if the WebGL
download grows too large, move `Resources/Characters/Enemies` to Addressables per world (not installed now).
No device or WebGL build was profiled in this pass.

## 2026-12-08: Zeus asset pack integration

### Imported paths
| What | Path | Shipped in the build? |
|---|---|---|
| Raw pack (manifest, README, frames, atlases, `Zeus_Base.png`, reference GIF/MP4) | `ArtSource/Zeus/` (outside `Assets/`) | No |
| Processing script | `Tools/build_zeus_sprites.py` → writes `ArtSource/Zeus/zeus_sprites.json` | No |
| Runtime atlases, 368×320 cells, one ground pivot | `Assets/_Game/Art/Characters/Zeus/Zeus_{Idle,Attack,Hit,Death}.png` | Yes |
| Animation clips + Animator controller | `Assets/_Game/Art/Characters/Zeus/Animations/` (`Zeus.controller`, `Zeus_*.anim`) | Yes |
| Runtime set (sprites, timings, impact frame, portrait refs) | `Assets/_Game/Resources/Characters/Zeus_AnimSet.asset` | Yes |
| Epic Fantasy portrait (≤1024 px) + soft figure mask | `Assets/_Game/Art/UI/Gods/Zeus_Selection.png`, `Zeus_Selection_Mask.png` | Yes |
| Portrait shader | `Assets/_Game/Resources/Shaders/OGA_GodPortrait.shader` | Yes |

The build contains one texture set only, the corrected atlases. The pack's individual frames, its original atlases and the reference videos are kept out of `Assets/`.

Rebuild after changing source art:
1. Run `python3 Tools/build_zeus_sprites.py`.
2. In Unity, run **One God Army → Art → Rebuild Zeus Sprites + Animator**.

### What was done
- **Art clean-up (script):**
  - The pack's clips used slightly different scales. Hit and Attack end about 4–5% smaller and 4–9 px off, and Death about 6% off.
  - Each clip's first and last frame was registered against the idle pose by alpha IoU (Death with the feet pinned). The correction is interpolated across the clip, so the drawn motion is kept but every clip starts and ends on the idle silhouette. Nothing pops or bounces when states switch.
  - All feet sit on one pivot, at (0.5, 0.05) of the cell.
- **Attack hand/weapon continuity:**
  - Source frames 3–4 were removed. In them the bolt dips in the front hand and then jumps to the throwing hand.
  - The two remaining hand swaps (frames 3 and 11 of the 14-frame clip) are covered by animation events (`Swap0`, `Swap1`) that spawn a small lightning crackle where the bolt reappears.
- **Idle:**
  - The approved 60 fps gameplay reference is the `Zeus_Base.png` pose with the feet planted and the body breathing on a 4 s loop. The rest of the clip's motion is lightning flicker.
  - In game, Idle is the base pose registered to the frames, plus breathing from the feet (procedural, every rendered frame) and flickering glows on the fist, bolt and eyes.
  - The pack's 16-frame transparent idle is a different version. It is kept in `ArtSource` as a fallback and is not shipped.
- **Animator (`Zeus.controller`):**

  | State or transition | Behaviour |
  |---|---|
  | Idle | Default state. |
  | Attack | 14 frames, 80 ms each. Speed follows the `AttackSpeed` parameter, fitted to the god's attack interval (about 1.34× at base stats). |
  | Hit | 12 frames, 80 ms each. |
  | Death | 16 frames, 110 ms each. Plays once and holds the last frame. |
  | Attack → Idle, Hit → Idle | Exit time 1. |
  | AnyState → Death | Fires on the `Death` trigger. Cannot re-enter itself. |
  | Death → Idle | Only on the `Reset` trigger (respawn or revive). |

  All transitions are hard cuts with no blending, so there is no ghosting. The Animator is ticked manually with the battle's delta time, so pause, 2× speed and the blessing freeze apply.
- **Gameplay connections:**
  - The `Impact` event sits on attack frame 8 (source frame 10, arm fully extended). Zeus's beam, damage, chain-lightning passive and on-hit effects now resolve on that event, once per attack (`Unit.pendingImpact`).
  - If a new swing starts before the previous impact fires, the old one resolves first. Damage is never lost or doubled.
  - Hit is priority-gated. It only plays on heavy or critical hits, with a 2.2 s cooldown, and never cuts an attack before its impact. Attack interrupts Hit.
  - On death, the bar hides, the clip holds its last frame for 0.6 s, the body fades, and then the existing despawn callback runs. The defeat screen waits for the animation.
- **God Selection / Upgrade (Gods page):**
  - Zeus uses the Epic Fantasy portrait in a gold frame.
  - The shader animates only the figure, through a soft mask: a 4 s breath plus slight sway. The painted sky and temple stay still.
  - Original procedural electric arcs crackle around the open palm and the bolt hand, with a pulsing bolt and eyes. Everything renders at the game's 60 fps.
- **Other menus** (Home pedestal, evolution cells, cards, battle HUD) use the cartoon Zeus idle with the same breathing and glows, through `PortraitView` / `SpriteIdleImage`.
- **Compression and optimisation:**

  | Target | Setting |
  |---|---|
  | Character atlases | Sprite (Multiple), Full Rect, no mipmaps, Clamp, alpha is transparency, max 2048, 128 PPU |
  | WebGL | DXT5 Crunched |
  | Android / iOS | ASTC 6×6 |
  | Portrait | DXT1 Crunched on WebGL, max 1024 |
  | Mask | 240×262 R8 |

### Testing performed (Play Mode)
- **Gods page:** checked with screenshots. The portrait animates. I found and fixed a seam in the arc noise where the angle wraps.
- **Each clip, stepped frame by frame in battle:**
  - Attack → Idle: no jump.
  - Hit → Idle: returns cleanly.
  - Death: holds the last frame, then fades.
  - Scale, ground pivot, alpha edges and continuity were checked on every frame.
- **Impact timing in live combat:** one `Impact` per attack, at about 0.59 of the clip, with attack count increasing by exactly one.
- **Full campaign battle with Zeus:** run by bot to the end, then the console was checked.
- **Console:** no new errors or warnings. The remaining warnings (UAC1001, CS0414) were there before this work.

### Known limitations / not done
- The pack does not include Walk, Special Attack, Ultimate, Summon or Victory, so they are not implemented. Zeus does not walk (the god is stationary). His active and ultimate abilities reuse the Attack clip.
- At very high attack speed (more than about 2.7 attacks/s from blessings), the clip is capped at 3× and restarts on each attack. The recovery frames are cut, but damage is still correct.
- The sprite Zeus does not get the procedural wings at the Ascended evolution. Evolution auras still show.
- The selection animation is a shader warp on the flat painting, because the layers cannot be separated. It moves the figure without moving the background, but it is not true per-limb animation.
- No WebGL build was produced in this pass. The import settings are set for it.

## Earlier milestones
- 2026-12-07: playable Zeus, Hades and Poseidon. Campaign, Endless, Titan Hunt, Tower and Dungeon. Blessings, merging, bosses, menus, chests, quests, local save. Enemy death animation.
