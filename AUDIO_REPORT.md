# One God Army — Divine Audio Update: Report

Status: installed and tested in Play Mode (on top of commit 25b2a56, not committed yet). 0 compile errors, 0 [Audio] warnings or exceptions.

## 1. What was produced
All sounds were generated in advance with ElevenLabs (Sound Effects v3 and Music v2.5) from original prompts, with no references to existing games or compositions. They are shipped as local OGG files, so the game makes no ElevenLabs calls at runtime and holds no API key.

| Group | Events | Clip files |
|---|---|---|
| Zeus | 15 | 44 |
| Hades | 20 | 60 |
| Poseidon | 16 | 48 |
| Hero / enemy combat (cb_*) | 33 | 97 |
| Bosses: Cerberus, Minotaur, Kraken, Sphinx, Jotun, Titan, Kronos, Chaos (Entrance, Attack, Special, Enrage, Death) | 40 | 120 |
| UI (ui_*) | 29 | 87 |
| Chests, rarity reveals, merge 2★/3★ | 13 | 38 |
| SFX total | 166 | 494 |
| Music: menu, god select, 8 world themes, boss, endless (seamless loops), victory/defeat (stingers) | 14 | 14 |

Most events have 3 variations, picked at random with no immediate repeat.

## 2. Processing
- SFX are trimmed and faded, then loudness-normalised:
  - UI, chest and combat: −18 LUFS.
  - Gods and bosses: −16 LUFS.
  - Ambience: −24 LUFS.
  - All peaks are kept at or below −1 dBFS.
- Ultimate loops use a 1 s equal-power crossfade.
- Music loops use a 2 s equal-power crossfade at −18 LUFS (god select at −22 LUFS). Victory and defeat are stingers.
- Encoding:
  - Format: OGG Vorbis, 44.1 kHz.
  - SFX: quality q6. Combat, UI, god and boss one-shots are mono.
  - Stereo: loops, ambiences and music.
  - Music: quality q5.
- Total size is about 30 MB: 13 MB of SFX and 17 MB of music.

## 3. Credits and licensing
- ElevenLabs Starter plan: 9,494 of 40,000 monthly credits used. Nothing was bought and the plan was not upgraded.
- Commercial use is included. Music can be used in an indie game within the revenue limits in the Eleven Music terms, and no attribution is needed. Do not re-publish the music tracks on their own on streaming services.
- The prompts and generation ids (manifest_sfx.tsv, manifest_music.tsv, gens.tsv, gens_music.tsv) are kept in the Claude project's shared files (audio/ folder), not in this repository.

## 4. Unity audio system (Assets/_Game/Scripts/Audio)
- AudioBus / AudioSettingsData:
  - Buses: Master, Music, Combat SFX, UI, God Abilities, Ambience and Voice.
  - Each bus has its own volume and mute, saved in PlayerPrefs.
- AudioEventLibrary:
  - Per-event settings: bus, volume, pitch jitter, priority, max voices, minimum interval, loop and ducking.
  - Clips load lazily from Resources/OGA_Audio.
  - The old Sfx.Play ids are mapped to the new events.
- AudioManager:
  - 24 pooled voices with priority stealing.
  - Anti-stacking and anti-clipping.
  - Music is ducked during an Ultimate.
  - Music crossfades between tracks; victory and defeat use a stinger channel.
  - Battle sounds pause while Time.timeScale is 0.
  - Ad pause through Sfx.AdStarted() and Sfx.AdFinished().
  - Handles app focus and pause.
  - Unlocks audio on WebGL at the first input.
  - Adds an AudioListener automatically.
- Sfx: the static facade that replaced the old stub in Core/Fonts.cs. BattleContext(god, world, endless) sets up each battle.
- CombatAudio: picks the sound from the weapon, projectile, element, body type and boss.
- OgaAudioImport (Assets/_Game/Audio/Editor):
  - Music streams from disk.
  - Short SFX use Decompress On Load.
  - Long SFX stay compressed in memory.
  - Combat and UI clips are forced to mono.

## 5. Gameplay hooks
Hooks fire on gameplay events only, never every frame.
- Battle start: picks the world music, or the boss and endless tracks.
- Attacks on the impact frame, matched to weapon, projectile or element.
- Projectile impacts and ability procs.
- God: hit, revive, death and victory.
- Deaths, with a different sound by body type.
- Bosses: entrance, special, enrage and death.
- Ultimate: activate, then a loop with the music ducked, then an end sound. A charge cue plays at 80% and "ready" plays once per charge.
- Victory and defeat stingers.
- Merges: separate 2★ and 3★ sounds.
- Chests: build-up, rarity reveal and rewards.
- Blessings: reveal and select.
- Gods: Zeus thunder impacts; Hades hands (rise, slam, vanish), fog and reveal; Poseidon tidal wave; minion spawns.
- Units: wings and titan steps.
- Battle and results screen: wave cleared, no mana, army full, battle level-up, gold, crystal and hero-unlock sounds.
- Menus:
  - Navigation, tabs, locked and error sounds.
  - Purchase and reward sounds.
  - God and hero unlock and upgrade.
  - Player level-up.
  - God-select music and god preview ambience.
- UIKit buttons can have their own sound.
- Not connected yet, because the features don't exist: countdown, equipment and blessing reroll.

## 6. Tests
- 0 compile errors. All 508 clips import with the rules above: music streams, 473 short clips use Decompress On Load, and 21 stay compressed in memory.
- Zeus, Olympus 1-10 against the Minotaur King (win):
  - Music changes were correct.
  - Music ducked to 40% during the Ultimate.
  - At most 18 voices played at once (the cap is 24).
  - About 60 FPS in the editor.
- Also played: Hades in Endless (10 waves), Zeus against the Fallen Titan, Poseidon in Endless, the menus, a chest and the defeat screen. No [Audio] warnings and no exceptions.
- Still to do:
  - Listen to the mix by ear.
  - Make a WebGL build.
  - Optional: add an AudioMixer asset at Resources/OGA_Audio/OGA_Mixer.
  - Commit the new files together with their .meta files.

## 7. Known limitations
- God and boss one-shots are mono, an artefact of how they were exported. They can be re-exported in stereo later.
- The mus_menu loop gets softer in its last seconds before it repeats.
