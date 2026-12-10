# ONE GOD ARMY — enemy prototype art pack v1.0

Complete roster transcribed from the five supplied screenshots: 8 worlds, 40 ordinary opponents and 8 bosses. Includes 248 distinct animation sheets (not 248 hand-drawn sequences) and 48 static portraits. Original programmatically drawn cartoon prototype assets; not final art at Zeus's level of detail. Some enemies share rig templates. Attacks/specials and creature silhouettes are simplified, not custom gameplay implementations. No Unity project or runtime was accessible for testing.

## Layout
- `Sprites/<world_id>/<enemy_id>/{idle,walk,attack,hit,death,special,portrait}.png`
- `manifest.json`: exact display names, world, role, weapon, relative size, animation dimensions, playback rates and ordering. Use name/ID mapping to existing definitions; do not overwrite existing balance.
- `ROSTER_PREVIEW.jpg`: contact sheet; exclude from builds.
- `INTEGRATION_PROMPT.txt`: instructions for the coding agent.
- `VALIDATION.json`: file-level validation; not an artistic or gameplay test.

Transparent RGBA PNG. Ordinary frames: 256×256 px. Boss frames: 512×512 px. Grid is 4 columns, row-major from top-left. Hit has 6 populated cells, not 8; unused cells are transparent. Idle 8 frames at 8 fps, walk 8 at 12, attack 8 at 12, hit 6 at 15, death 8 at 10, boss special 12 at 12. Unity rendering target can be 60 FPS; source sprite animation samples are lower than 60. Flying creatures use hovering/flapping for walk. Ground pivot is a suggested common normalized reference, verify visually for each creature and death poses. For bosses normalize physical sprite size first (e.g. twice pixels-per-unit compared to normal frames), then apply existing relative-size values only once. Most figures are front-right/three-quarter approximations. No left-facing duplicates.

The pack is for integration and gameplay testing. Review attack alignment, bow/projectile direction, boss-special timing, creature poses and exact silhouette before production. Existing AI, stats, effects, damage and enemy identifiers should be preserved. Only replace art through a reversible import.
