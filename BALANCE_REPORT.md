# One God Army: balance report

Divine Progression Update, Phase 1 · 2026-12-14 · Unity 6000.6.12f1

All numbers below were measured in the Editor by `BattleSimulator`: real battles with the real combat code, played by
a bot through the same calls the HUD uses (1/30 s steps, no effects). Raw results are in `Logs/BattleSim/*.csv`
(not committed). Bots: **Skilled** (balanced army, merges at once, sensible blessings and timing), **Casual** (slow,
random cards and blessings), **Spam** (first card only, no merging), **Afk** (never summons). A bot is not a person:
use these waves to compare settings, not as a promise for a real player.

## 2026-12-24 update: equal Army Capacity, merge abilities, shorter Endless

Changes, then one retune with all of them in (skilled bot, two runs per cell unless noted):

| | Before | Now |
|---|---|---|
| Army Capacity cost | 1 / 1 / 2 / 3 / 4 by rarity | 1 place for every hero; the maximum still grows 6 to 16 with god level |
| Merge 2 stars | more stats | more stats + a second ability (the hero's own, or a role skill) |
| Merge 3 stars | more stats | more stats + a Divine power by role (e.g. Whirlwind, Arc Surge, Divine Aegis, Death Mark) |
| Card hero health | 100% | 85% (`heroHealth`) |
| Temporary summons (minions, skeletons, Ultimate army) | 60% of the copied hero | 42% (`summonHealth`) |
| Endless growth after the taper | HP x1.025, damage x1.014 per wave | HP x1.07, damage x1.07 per wave, taper to wave 25 |
| Endless squads | gap 5.2 s, up to 28 enemies, +0.7 per wave | gap 4.2 s down to 2.4 s, up to 22, +0.5 per wave; pause between waves 1.2 s |
| A wave that drags on | nothing | after 32 s (62 s on a boss wave) enemies deal +3.5% damage per second |
| Endless start | wave 1 only | wave 1 or a checkpoint (11, 21, 31...) once the record is 5 waves past it |
| Checkpoint start | | all Battle XP of the skipped waves (blessings first), the army filled and merged (2 stars, 3 stars from wave 31), full mana and Ultimate, 8 calm seconds; rewards pay played waves fully and skipped ones at 25% |
| Zeus | | god health 2900, Ultimate power 4.6, Lightning Golem / Thunder Hydra / Sky Titan / Storm Dragon / Divine Guardian a little stronger |
| Poseidon | | Tidal Blessing regeneration 0.9%/s |
| Campaign worlds 4 to 6 | difficulty 1.40 / 1.36 / 1.30 | 1.34 / 1.30 / 1.25 |

Equal capacity alone made armies much stronger: Endless at god level 20 went from about wave 30 to wave 70 to 83, and
level 10 from 17 to 36 to 48 (one run each took up to an hour). After the retune:

| God level | Zeus | Hades | Poseidon | Run length from wave 1 |
|---|---|---|---|---|
| 1 | 10 | 10 | 7.5 | 4 to 5 min |
| 5 | 16.5 | 10.5 | 11.5 | 6 to 10 min |
| 10 | 24 (3 runs) | 23 | 24.5 | 12 to 15 min |
| 20 | 35 (3 runs) | 40.5 | 48.5 | 23 to 34 min |
| 30 | 42 (3 runs) | 47 | 52.5 | 29 to 35 min |
| 50 | 49 (3 runs) | 54 | 57.5 | 34 to 37 min |

Short battles come from the checkpoints: a run from the furthest checkpoint reaches the same record as a full run
(level 20 from wave 21: Zeus 33, Hades 40, Poseidon 47; level 50 from wave 41: 48.5 / 52 / 54) in a fraction of the
time, because it starts 5 to 14 waves below the record. A full run from wave 1 is still there for players who want it.
Zeus stays about 10% behind the other two at high levels, inside the spread of earlier versions.

Campaign at the recommended level: skilled bot **51 of 51** wins, casual bot **31 of 36** (losses only on world
bosses; before this update 32 of 36). Rule tests: **56 of 56** pass, 6 of them new (every hero learns two new
abilities, 2-star and 3-star merges teach them, card heroes and summons have less health, checkpoints open 5 waves
after them, a checkpoint start brings its wave, mana and Battle XP, and calm seconds before its enemies).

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
| Same card repeatedly | no cost | +60% cooldown per repeat, up to 6 repeats |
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

## 4. Endless results (final values, skilled bot, four runs per cell)

Average wave, lowest and highest run in brackets:

| God level | Target | Zeus | Hades | Poseidon |
|---|---|---|---|---|
| 1 | 5-10 | 10.0 (10-10) | 9.8 (9-10) | 9.2 (8-10) |
| 5 | 10-15 | 10.0 (10-10) | 10.0 (10-10) | 11.5 (10-16) |
| 10 | 15-25 | 17.2 (13-20) | 20.2 (19-23) | 15.0 (14-16) |
| 20 | 25-40 | 38.0 (28-47) | 26.0 (24-30) | 31.0 (24-39) |
| 30 | 40-60 | 50.2 (50-51) | 45.8 (33-50) | 50.0 (50-50) |
| 50 | 70+ | 81.5 (65-101) | 71.2 (62-80) | 78.8 (70-90) |

All 18 averages are inside their target. Single runs can still fall outside it.

Other play styles (two runs each, averages, Zeus / Hades / Poseidon):

| Bot | Level 1 | Level 20 |
|---|---|---|
| Casual | 10 / 10 / 6.5 | 23.5 / 20.5 / 17.5 |
| Spam one card | 6 / 6.5 / 5 | 19 / 14 / 10 |
| Afk (measured before the final tuning) | 3 / 3 / 4 | 9 / 9 / 10 |

Changes in the final tuning round: Thunder Knight weaker (510 health, 28 damage); Water Golem, Trident Guardian, Sea
Serpent, Tide Mage, Cerberus, Bone Titan, Undead Dragon and Soul Emperor stronger; the repeated-card cooldown grows for
up to 6 repeats instead of 4; campaign worlds 2 to 7 harder, world 8 slightly easier.

## 5. Ultimate frequency

Average seconds between casts for the skilled bot: Zeus 78 to 198, Poseidon 83 to 124, Hades 109 to 150. This is longer
than the recharge time because charging stops between waves, and because Hades' charge waits until his temporary army is
gone. Before: 10, 4 and 13 s.

## 6. Campaign

Recommended Combat Power is shown on the home screen and for each stage on the map. It is a guide and locks nothing.

| Test | Result |
|---|---|
| Skilled, recommended level, 17 stages in all 8 worlds, 3 gods | 50 of 51 won (Zeus lost the last stage) |
| Casual, recommended level, 12 stages, 3 gods | 32 of 36 won (all 4 losses with Poseidon at world bosses) |
| Skilled, half the recommended level, 4 world bosses, 3 gods | 3 of 12 won |

The reference player has god level 28 and hero level 8 at the last stage. That these levels are reached without
purchases is an estimate from the reward formulas, not a measured play-through. Tower floors 5, 10, 15 and 25 were won
with all three gods at god levels 5, 12, 16 and 22; floor 40 was lost at god level 28. Titan Hunt (2) and the Dungeon
were won at fitting levels. Tower, Titan Hunt and Dungeon were measured before the last hero changes.

## 7. Rule tests

`OneGodArmy.Simulation.RuleTests.RunAll()` (Play Mode): all 50 checks pass. They cover XP paid once, queued
level-ups, pausing, blessing caps, recharge times, no double cast, the 20% boss cap, capacity with refused summons,
merging and death, enemies that rise once, stun and healing limits, reset between battles and old saves.

Problems found by the tests and fixed: a crash when a unit revived from a poison or burn tick (old bug), the boss cap
being exceeded slightly by damage bonuses, and an error when a battle closed while Hades' soul effect was still flying.

A live Hades battle at 2x speed ran at about 60 FPS in the Editor with no console errors.

The WebGL build finishes with 0 errors and was started in a browser at phone size (375 x 812): home screen, popups,
Endless battle and summoning work with simulated touch, with no console errors. Speed in the browser could not be judged
because the window was in the background. The build is about 75 MB since the sound and music were added (41 MB before).

The `InputUpdateType.None` error of the previous build came from Unity's App UI package, which the game does not use. The
define `APP_UI_EDITOR_ONLY` (WebGL, Android, iOS) now keeps that package out of builds. No package was changed.

## 8. Remaining problems

- **Single runs vary:** Hades at level 50 fell at wave 62 once, Zeus at 65; Hades at level 30 fell at wave 33 once.
- **Level 1 and 5** runs mostly end at the first boss (wave 10).
- **Casual players with Poseidon** have the hardest time: wave 17.5 at level 20, and all casual campaign losses.
- **Long runs:** a level 50 run lasts 41 to 82 minutes at 1x speed.
- **Tower floor 40** needs more than god level 28.
- Four runs per cell show the range only roughly. Real players on real phones have not tested this balance yet.
- Frame rate was not measured on a phone, and the new build was not tried on a real iPhone.
