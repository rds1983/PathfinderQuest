# Asset Licenses & Attribution

Every asset used in Pathfinder Quest (art, audio, fonts, etc.) must have an entry in the table below. See [README.md](README.md) for conventions.

- **Generated** assets: state who/what generated them; default license is the project's MIT License.
- **Downloaded** assets: include the author/source URL, license, and attribution text. Save the license text under `Licenses/Texts/` when required.
- Asset paths are relative to `PathfinderQuest/Assets/`.

## Inventory

| Asset | Type | Source | Attribution | License | Notes |
| --- | --- | --- | --- | --- | --- |
| `Source/Images/Characters/hero/*.png` | Image (atlas source) | Generated | Pathfinder Quest contributors | MIT | Twelve 32×32 hero source frames (`hero-{down,left,right,up}-{idle,walk-a,walk-b}.png`) packed into the hero atlas. |
| `Binary/Atlases/Characters/hero.png` + `.xmat` | Image (generated atlas) | Generated | Pathfinder Quest contributors | MIT | Build artifact generated from `Source/Images/Characters/hero/*.png` by `Tools/generate-atlases.bat` (gitignored, not committed): 256×128 atlas PNG plus Myra region XML. |
| `Source/Images/Portraits/portraits/*.png` | Image (atlas source) | Generated | Pathfinder Quest contributors | MIT | Nine 64×64 pixel-art portraits (`portrait-elder`, `portrait-fisher`, `portrait-wren`, `portrait-baker`, and class portraits `portrait-fighter`, `portrait-wizard`, `portrait-cleric`, `portrait-rogue`, `portrait-monk`). |
| `Binary/Atlases/Portraits/portraits.png` + `.xmat` | Image (generated atlas) | Generated | Pathfinder Quest contributors | MIT | Build artifact generated from `Source/Images/Portraits/portraits/*.png` by `Tools/generate-atlases.bat` (gitignored, not committed): 512×256 atlas PNG plus Myra region XML (9 regions). |
| `Source/Images/Tiles/placeholder-tiles/*.png` | Image (atlas source) | Generated | Pathfinder Quest contributors | MIT | Thirty-five 32×32 source images packed into the town atlas: 8 tiles (`grass`, `dirt`, `water`, `stone-wall`, `wood-floor`, `roof`, `door`, `tree`), 5 props (`well`, `sign`, `barrel`, `crate`, `lamp`), 4 building signs (`sign-inn`, `sign-shop`, `sign-temple`, `sign-hall`), 2 dungeon interactables (`dungeon-chest`, `dungeon-rune`), 4 NPCs (`npc-villager`, `npc-guard`, `npc-merchant`, `npc-elder`), 4 overworld points of interest (`poi-shrine`, `poi-ruins`, `poi-cave`, `poi-camp`), 6 visible map enemy sprites (`enemy-wolf`, `enemy-goblin`, `enemy-bandit`, `enemy-statue`, `enemy-troll`, `enemy-spider`), and 2 overworld location icons (`location-town`, `location-millbrook`). |
| `Binary/Atlases/Tiles/placeholder-tiles.png` + `.xmat` | Image (generated atlas) | Generated | Pathfinder Quest contributors | MIT | Build artifact generated from `Source/Images/Tiles/placeholder-tiles/*.png` by `Tools/generate-atlases.bat` (gitignored, not committed): 512×256 atlas PNG plus Myra region XML (35 regions). |
| `Binary/Images/UI/title-banner.png` | Image | Generated | Pathfinder Quest contributors | MIT | 480×120 px placeholder title banner. Text rendered with the system Segoe UI font (no font file redistributed). |
| `Binary/Audio/Sfx/placeholder-beep.wav` | Audio (SFX) | Generated | Pathfinder Quest contributors | MIT | 0.18 s 660 Hz beep, 16-bit PCM mono 44.1 kHz. |
| `Binary/Audio/Music/placeholder-theme.ogg` | Audio (Music) | Generated | Pathfinder Quest contributors | MIT | 8 s looping placeholder melody, OGG Vorbis mono 22.05 kHz (converted from generated WAV with ffmpeg/libvorbis). |
| `Documentation/Images/gameplay.png` | Screenshot | Generated | Pathfinder Quest contributors | MIT | Gameplay screenshot of the first town captured from the running game for `README.md`; refresh after notable visual changes. |
| `Source/Images/UI/*.png` | Image (atlas source) | Generated | Pathfinder Quest contributors | MIT | Pixel-art UI graphics packed into the UI atlas: nine-patch `button`, `button-over`, `button-down`, `select`, `textfield`, `panel`, plus `checkbox`, `checkbox-checked`, `cursor`, `selection`. |
| `Binary/Atlases/UI/ui-atlas.png` + `.xmat` | Image (generated atlas) | Generated | Pathfinder Quest contributors | MIT | Build artifact generated from `Source/Images/UI/*.png` by `Tools/generate-atlases.bat` (gitignored, not committed): UI texture atlas and Myra region XML used by `Binary/UI/styles.xmms`. |
| `Binary/Fonts/VT323-Regular.ttf` | Font | Downloaded | VT323 Project Authors (Peter Hull) | SIL Open Font License 1.1 | Pixel-style UI font from Google Fonts (`https://github.com/google/fonts/tree/main/ofl/vt323`). Full license text: `Licenses/Texts/VT323-OFL.txt`. |

Empty `.gitkeep` markers are not assets.
