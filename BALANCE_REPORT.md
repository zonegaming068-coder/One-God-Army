# One God Army: balance report

Divine Progression Update, Phase 1 · 2026-12-14 · Unity 6000.6.12f1

All numbers below were measured in the Editor by `BattleSimulator`: real battles with the real combat code, played by
a bot through the same calls the HUD uses (1/30 s steps, no effects). Raw results are in `Logs/BattleSim/*.csv`
(not committed). Bots: **Skilled** (balanced army, merges at once, sensible blessings and timing), **Casual** (slow,
random cards and blessings), **Spam** (first card only, no merging), **Afk** (never summons). A bot is not a person:
use these waves to compare settings, not as a promise for a real player.

## 1. What was wrong

| Cause found in the code | Effect measured before the change (god level 1, Endless) |
|---|---|
| Ultimate charged from its own damage and from every kill, started at 15% | one Ultimate every 1 to 13 s on average |
| A blessing after every wave, large values, no useful caps | 41 to 57 blessings in one battle |
| Enemy strength grew almost linearly (about 8x at wave 34) | army power grew multiplicatively and ran away |
| 16 heroes + 12 permanent minions, star bonuses x3.2 HP and x3.0 damage | up to 44 minions at once |
| Boss helpers in Endless ignored the wave number | bosses were harmless |

Skilled bot, old balance, level 1: Zeus reached wave 58, Hades 42, Poseidon 45. **None was defeated**; the runs were
stopped by the 45 minute limit with the god at 100% health. Pressing only one card also never lost (waves 27 to 41 in
30 minutes). With no summons at all Hades did not lose either; Zeus and Poseidon fell at wave 10. All 21 campaign test
battles were won.

## 2. Previous and new balance

| | Before | Now |
|---|---|---|
| Blessings | after every wave | only on a new Battle Level (max 19 per battle) |
| Ultimate | charged by damage and kills | time in active combat only: Zeus 75 s, Poseidon 80 s, Hades 90 s |
| Ultimate vs boss | unlimited | at most 20% of the boss' health per cast |
| Cooldown reduction | unlimited | max 25% (blessings 15%, Awakened evolution 5%, 5% left for later systems) |
| Army | 16 heroes | Army Capacity 6 (god level 1) to 16 (level 50); cost 1 / 1 / 2 / 3 / 4 |
| Temporary summons | 12, permanent | 4 for 14 s (Hades 7); Ultimate army separate: 6 for 18 s |
| Mana | start 5, 0.55/s | start 4, 0.42/s |
| Star 3 unit | HP x3.2, damage x3.0, speed x1.35 | HP x2.35, damage x2.05, speed x1.18 |
| Same card repeatedly | no cost | +60% cooldown per repeat, up to 4 repeats |
| Healing | unlimited | heroes 5%/s, god 0.8%/s of max health, all sources together |
| Stuns and freezes | could be permanent | max 3.5 s, then 2 s immunity (bosses 6 s) |
| Heal between waves | 15% | 10%, heroes only |

Core blessing ranks: damage 8% x5, max health 10% x5, attack speed 5% x5, mana regeneration 5% x4, ultimate cooldown
5% x3, critical chance 3 points x5, lifesteal 2 points x5, damage reduction 4% x5. Ranks add up, they never multiply.
New: Aegis Ward, Bulwark of Ajax (tanks), Eagle Eye (ranged), Asclepius' Gift (healers), Wings of Nike (flying),
Elemental Resonance, Phalanx (balanced army).

## 3. Enemy scaling in Endless

Strength relative to the base enemy, health / damage:

| Wave | Before | Now |
|---|---|---|
| 1 | 1.0x / 1.0x | 2.2x / 1.9x |
| 5 | 1.7x / 1.6x | 3.5x / 2.6x |
| 10 | 2.6x / 2.3x | 5.7x / 3.6x |
| 20 | 4.7x / 3.7x | 9.4x / 5.0x |
| 30 | 6.9x / 5.2x | 12.0x / 5.7x |
| 40 | 9.3x / 6.6x | 15.4x / 6.6x |
| 50 | 11.7x / 8.1x | 19.7x / 7.5x |
| 70 | 16.7x / 11.0x | 32.3x / 10.0x |

The design values 1.12 and 1.08 are the growth per wave up to wave 6. They then fall evenly to 1.025 and 1.014 at wave
19. With an unbroken 1.12^(wave-1) curve a wave 70 enemy would have about 2500x health, so the level 50 target could
not be reached with capped blessings. Wave 1 starts at 2.2x / 1.9x because level 1 gods were still reaching wave 19.
Everything is in `GameConfig.asset` > Balance.

## 4. Endless results (skilled bot, two runs per cell)

| God level | Target | Zeus | Hades | Poseidon |
|---|---|---|---|---|
| 1 | 5-10 | 12, 10 | 10, 10 | 10, 9 |
| 5 | 10-15 | 18, 10 * | 10, 10 | 10, 10 * |
| 10 | 15-25 | 18, 19 | 17, 15 | 13, 15 |
| 20 | 25-40 | 30, 35 | 26, 30 | 24, 29 |
| 30 | 40-60 | 51, 50 | 49, 40 | 55, 50 |
| 50 | 70+ | 76, 80 | **65, 61** | 80, 85 |

\* measured one tuning step earlier (bosses slightly stronger, late growth slightly higher).
Every run ended in a defeat; none hit the wave or time limit.

Other play styles (one run each, Zeus / Hades / Poseidon):

| Bot | Level 1 | Level 20 |
|---|---|---|
| Casual | 9 / 8 / 6 | 28 / 21 / 16 |
| Spam one card | 10 / 9 / 5 | 28 / 18 / 12 |
| Afk | 3 / 3 / 4 | 9 / 9 / 10 |

## 5. Ultimate frequency

Average seconds between casts for the skilled bot: Zeus 83 to 142, Poseidon 89 to 120, Hades 114 to 141. This is longer
than the recharge time because charging stops between waves, and because Hades' charge waits until his temporary army is
gone. Before: 10, 4 and 13 s.

## 6. Campaign

Recommended Combat Power is shown on the home screen and for each stage on the map. It is a guide and locks nothing.

| Test | Result |
|---|---|
| Skilled, recommended level, stage 1-1 and all 8 world bosses, 3 gods | 27 of 27 won |
| Casual, recommended level, 7 stages, 3 gods (before the last Hades and Poseidon buffs) | 18 of 21 won |
| Skilled, half the recommended levels, 4 world bosses, 3 gods (same note) | 2 of 12 won |

The reference player has god level 28 and hero level 8 at the last stage. That these levels are reached without
purchases is an estimate from the reward formulas, not a measured play-through. Titan Hunt (2), Tower floors 1 and 10
and the Dungeon were won at fitting levels; Tower floor 25 was lost at god level 22, after which Tower growth was
lowered from 6% to 4.5% per floor (not simulated again).

## 7. Rule tests

`OneGodArmy.Simulation.RuleTests.RunAll()` (Play Mode): all 50 checks pass. They cover XP paid once, queued
level-ups, pausing, blessing caps, recharge times, no double cast, the 20% boss cap, capacity with refused summons,
merging and death, enemies that rise once, stun and healing limits, reset between battles and old saves.

Problems found by the tests and fixed: a crash when a unit revived from a poison or burn tick (old bug), the boss cap
being exceeded slightly by damage bonuses, and an error when a battle closed while Hades' soul effect was still flying.

A live Hades battle at 2x speed ran at about 60 FPS in the Editor with no console errors.

The WebGL build finishes with 0 errors (about 40 MB) and was started in a browser at phone size: home screen, Endless
battle, summoning, XP bar, Ultimate and capacity work, with mouse and with simulated touch. Speed in the browser could
not be judged because the window was in the background.

## 8. Remaining problems

- **Hades at level 50** reaches 61 to 65, below the 70+ target.
- **Level 1** is at the top edge of its target with perfect play (one Zeus run reached 12).
- **Waves 10, 20, 30...** are where many runs end: a boss and a modifier meet there.
- **One-card play** with Zeus (Thunder Knight) still reaches wave 28 at level 20, close to a balanced army.
- **Long runs:** a level 50 run lasts 43 to 59 minutes at 1x speed.
- **Campaign is comfortable** for a skilled player at the recommended level (god usually near 100% health).
- Two runs per cell show the range only roughly. Real players on real phones have not tested this balance yet.
- Frame rate was not measured on a phone, and the new build was not tried on a real iPhone.
- **One browser console error at start:** `InputUpdateType.None is not a valid update mask`. It was not in the 11 December
  build. It appears while Unity's App UI package (installed through `com.unity.ai.inference`) starts its touch support;
  that is the likely source, not proven. Clicks and simulated touch worked in spite of it. No package was changed.
