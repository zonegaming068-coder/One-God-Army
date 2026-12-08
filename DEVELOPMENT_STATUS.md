# One God Army: development status

Branch: `claude/one-god-army-v1` · Unity 6000.6.12f1 (URP 2D)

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
