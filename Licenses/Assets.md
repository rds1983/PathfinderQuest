# Asset Licenses & Attribution

Every asset used in Pathfinder Quest (art, audio, fonts, etc.) must have an entry in the table below. See [README.md](README.md) for conventions.

- **Generated** assets: state who/what generated them; default license is the project's MIT License.
- **Downloaded** assets: include the author/source URL, license, and attribution text. Save the license text under `Licenses/Texts/` when required.
- Asset paths are relative to `PathfinderQuest/Assets/`.

## Inventory

| Asset | Type | Source | Attribution | License | Notes |
| --- | --- | --- | --- | --- | --- |
| `Binary/Images/Characters/hero.png` | Image | Generated | Pathfinder Quest contributors | MIT | Placeholder hero sprite sheet, 96×128 px. 32×32 frames: 3 columns (idle, walk A, walk B) × 4 rows (down, left, right, up). |
| `Source/Images/Tiles/placeholder-tiles/*.png` | Image (atlas source) | Generated | Pathfinder Quest contributors | MIT | Eight 32×32 source tile images (`grass`, `dirt`, `water`, `stone-wall`, `wood-floor`, `roof`, `door`, `tree`) packed into the tiles atlas. |
| `Binary/Atlases/Tiles/placeholder-tiles.png` + `.xmat` | Image (generated atlas) | Generated | Pathfinder Quest contributors | MIT | Build artifact generated from `Source/Images/Tiles/placeholder-tiles/*.png` by `Tools/generate-atlases.bat` (gitignored, not committed): 256×128 atlas PNG plus Myra region XML. |
| `Binary/Images/UI/title-banner.png` | Image | Generated | Pathfinder Quest contributors | MIT | 480×120 px placeholder title banner. Text rendered with the system Segoe UI font (no font file redistributed). |
| `Binary/Audio/Sfx/placeholder-beep.wav` | Audio (SFX) | Generated | Pathfinder Quest contributors | MIT | 0.18 s 660 Hz beep, 16-bit PCM mono 44.1 kHz. |
| `Binary/Audio/Music/placeholder-theme.ogg` | Audio (Music) | Generated | Pathfinder Quest contributors | MIT | 8 s looping placeholder melody, OGG Vorbis mono 22.05 kHz (converted from generated WAV with ffmpeg/libvorbis). |

Empty `.gitkeep` markers are not assets.
