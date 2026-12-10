# ONE GOD ARMY — Hades Final Asset Pack v1.0

The approved dark-haired Hades gameplay design and separate realistic fantasy selection art. This is a conversion and packaging of the generated artwork, not a new fully rigged character.

- Sprites/Gameplay: 10 clips, Hades_Model.png, including 240-frame approved idle (60 FPS / 4 s).
- Sprites/VFX: 5 clips, including left-facing SoulDrainProjectile, hands rise/slam, 20-frame universal skeleton spawn, and 12-frame derived fog fade.
- Sprites/Selection: static cinematic portrait. References/: original 60 FPS video previews and transparent WebM.
- Source/: original selected GIF/PNG assets for review; do not import alongside production textures.
- manifest.json: 15 clips, 452 samples, 30 PNG sheets, 384x384 cells, 4 columns, top-left row-major. The last idle sheet is page 15. Skeleton spawn is split into pages of 16 and 4 frames. All frame/event indices in manifest are zero-based.
- VALIDATION.json: PNG decoding, dimensions, alpha content and canvas-edge check. No frame has alpha touching the *new* padded canvas edge; the fog reveal last frame is intentionally empty. This does not certify that source art was free of clipping or ghost fragments.

The original generated GIFs use palette transparency; converting to RGBA does not restore lost semitransparency. Some source drawings have differing body proportions, cropped effects or local artifacts. Canvas padding cannot reconstruct missing pixels; visual review in Unity is required. Clip pivot/scale and FPS choices are approximate starting settings. The 60 FPS idle is decoded from the approved WebM; other clip samples retain original artwork. Fog reveal is a procedural opacity fade of the final spawn frame, not an independently drawn swirling sequence. No separate selection mask is included. Unity has not been run here.

Read INTEGRATION_PROMPT.txt and manifest.json before integration. Keep Source/ and References/ outside runtime Assets except assets intentionally used by the game. Existing stats and simulation are authoritative.
