# One God Army: development status

Branch: `claude/one-god-army-v1` · Unity 6000.6.12f1 (URP 2D)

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
