# Pathfinder Quest — Tasks & Roadmap

Work top to bottom unless priorities change. After a task is confirmed finished, remaining tasks may be reorganized freely. Break large tasks into smaller ones whenever useful.

`[ ]` todo · `[~]` in progress · `[x]` done (only after developer confirmation)

**End goal:** a 30–40 hour main quest plus substantial side quests, with a huge Pathfinder-faithful bestiary. Gameplay structure/feel is inspired by Dragon Quest-style 2D JRPGs; rules/mechanics and monsters come from Pathfinder.

## Milestone 0 — Project Foundation

- [x] Create `PathfinderQuest.slnx` with `PathfinderQuest` (MonoGame, .NET 10, C#) and `PathfinderQuest.Tests` (xUnit)
- [x] Configure NLog (console + file targets) and wire it into the game startup
- [x] Integrate Myra UI and XNAssets binary asset manager pointed at `PathfinderQuest/Assets/Binary`
- [x] Implement JSON data loading from `PathfinderQuest/Assets/Json` with schema validation and unit tests
- [x] Create `Licenses/` conventions and record dependency licenses (MonoGame, Myra, XNAssets, NLog, JsonSchema.Net); document asset folder conventions in `Documentation/`
- [x] Produce first placeholder/generated art and audio assets and record their licenses/attribution in `Licenses/`

## Milestone 1 — First Playable: Hero Moves in Hearthglen (Early Priority)

Goal: launch the game and walk the hero around the starting village.

- [x] Game window, fixed-timestep loop, 2D camera
- [x] Tile-based town map loaded from JSON data
- [x] Hero sprite with 4-direction idle/walk animation
- [x] Keyboard/gamepad movement with tile/object collision
- [x] Hearthglen layout: buildings, props, NPCs, exits, boundaries
- [x] Final Milestone 1 check: review movement/collision test coverage and build/run docs

## Milestone 2 — Pathfinder Character Creation & Party

- [x] Pathfinder character model: ability scores, ancestry, heritage, background, class, skills, feats, proficiency, HP, AC, saves
- [x] Character creation rules and validation with unit tests
- [x] Myra UI for creating the player's main hero
- [x] Companion authoring (designed by us) and recruitment events
- [x] Party management UI, maximum party size 4

## Milestone 3 — World Exploration

- [x] Refactor to "everything is UI" architecture (minimal `Game1`, `PQ` singleton holder, `GameView`/`GameScreen` widgets)
- [x] Map system: tile maps, triggers, doors, map transitions
- [x] Overworld travel, encounters, and points of interest
  - [x] Overworld points of interest with inspectable landmarks and custom sprites
  - [x] Data-driven encounter definitions and scripted encounter triggers
  - [x] Encounter presentation screen (pre-combat) and `--encounter` test flag
- [x] Visible map enemies (avoidable on the map) and hover info
  - [x] Visible enemy markers on maps that trigger encounters on contact instead of random step encounters
  - [x] Enemy AI: idle wandering, chase the player when spotted, return home when lost (slower than hero; faster in locations than overworld)
  - [x] Hover tooltip with approximate enemy list and danger level based on party lore skills
  - [x] Distinct overworld presentation (zoomed-out camera and Overworld HUD label)
- [x] Overworld location icons: towns/locations entered by standing + E, leaving returns to the icon, HUD hint
- [x] Multiple towns and cities with enterable interiors
  - [x] Additional town/city maps and building interiors (Millbrook with inn and temple interiors and town NPCs)
  - [x] Shops and inns with service UI
  - [x] Town-specific services and additional flavor
- [x] Dungeons
  - [x] Dungeon map layouts (rooms, corridors, dead ends, doors)
  - [x] Chests, traps, and interactable dungeon objects
  - [x] Boss rooms and dungeon objectives
- [x] Dialogue system and NPC interaction (linear multi-page JRPG popups with portraits/speakers; walk-to-talk)
- [x] Quest system, objectives, and journal
- [x] Inventory, equipment, loot, and gold
- [x] Save/load system (persist world position, quest flags, inventory, and party)

## Milestone 4 — Turn-Based Pathfinder Combat

- [x] Combat engine core: initiative, turn order, 3-action economy, grid movement, attacks, AC, saves, damage, conditions
- [x] Combat abilities, spells, and consumables loaded from JSON data
- [x] Enemy AI profiles and action selection
- [x] Combat UI (Myra): turn order, action bar, target selection, combat log
- [x] XP, leveling, and feat/spell selection
- [x] Victory/defeat, rewards, retreat, and party defeat handling
- [x] Unit tests for combat rules

## Lore & Story (After Milestone 4, Before Bestiary)

All lore and story documents live in `Documentation/Lore/`. The world uses a standard high-fantasy setting and is **strictly monotheistic** (one Creator/God, in the spirit of LOTR; divine servants are not gods and there is no pantheon). Story tone: simple and classic in the spirit of Final Fantasy IV, with clear stakes, personal drama, and moral ambiguity (duty vs. conscience, redemption, costly loyalty) rather than a convoluted plot.

- [x] World lore bible: creation/cosmology, the one God and faith, magic, history, calendar, and cosmology
- [x] Regions, settlements, factions, and cultures (elves, dwarves, halflings, humans, and other peoples)
- [x] Main story arcs, chapters, and key characters
- [x] Side quest hooks and regional conflicts
- [x] Story-driven bestiary priorities: which monsters and creature types belong in each region/story arc (informs Milestone 5)

## Milestone 5 — Monster Bestiary (Story-Driven)

Goal: implement the Pathfinder bestiary described in `Documentation/Lore/07-bestiary-priorities.md` — only the monsters listed there, worked through in lore priority order (no arbitrary 200+ quota). Use Pathfinder monster names, traits, and abilities.

- [x] Data-driven monster schema: id, family/type, traits, level, stats, actions, abilities, resistances/weaknesses, loot, XP reward, AI, sprite, environment
- [x] Monster content pipeline and validator/tests: every monster loads, references resolve, unique ids/names, valid sprites
- [x] Starting bestiary batch: Priority 1 Eastmarch entries from `07-bestiary-priorities.md`, plus the monsters needed by existing fights (Skeleton Warrior, Zombie, Young Red/Blue Dragon)
- [x] Priority 2 lore-listed monsters: sacred-site guardians and the waking dead
- [x] Priority 3 lore-listed monsters: the Ironpeaks and Ironhold
- [x] Priority 4 lore-listed monsters: the Sylvanwood and Silvanor
- [x] Priority 5 lore-listed monsters: Alden, the Crownlands, and the Hollow Deep
- [x] Priority 6 lore-listed monsters: the Blighted North and wider world
- [x] Level, environment, and encounter-role spread across the lore-listed monsters (minions, skirmishers, brutes, casters, bosses)
- [x] Monster templates and variants listed in the lore doc: elite, young, ancient, blighted, skeletal, swarm
- [x] Generated unique enemy sprite for every monster (one visually distinct `monster-<id>` region per bestiary entry; palette/pixel-art variants where sensible)
- [x] Encounter builder using Pathfinder level budgets and group compositions
- [x] Keep `TASKS.md` and the Lore bestiary priorities synchronized as entries are added

## Milestone 6 — Content & World Building (30–40 Hour Target)

Goal: a 30–40 hour main quest plus substantial optional side content.

Setting/tone: standard high fantasy (elves, dwarves, dragons, undead, ancient ruins, magic, etc.) for the world, plot, locations, and characters; Pathfinder rules and monster names still govern mechanics and the bestiary.

- [ ] Main story arcs/chapters with clear goals, twists, and memorable locations (target 30–40 hours total with combat and exploration)
  - [ ] Chapter 1 — Trouble in the Wilds: fully playable opening chapter
    - [x] Scripted scene engine data schema/loader: data-driven scenes (`Scripts/`), validator/tests covering narration, dialogue/portraits, conditions, flags, and one-shot triggers
    - [x] Scripted scene runtime: full-screen Myra `SceneScreen` widget with narration/portraits, keyboard/click advancing (and skip/continue), returning to exploration
    - [x] Story state persistence: save/load story flags and one-shot scene/trigger history; support starting/completing quests from scenes
    - [x] Chapter 1 intro scene: play automatically after character creation/new game, establish the Eastmarch and Hearthglen hook, then place the party in Hearthglen ready to begin
    - [ ] Chapter 1 quest flow:
      - [x] Gloomroot Rune objective support: `inspectPointOfInterest` objective type, target map/POI resolution, `QuestLog.NotifyPointOfInterestInspected`, GameView hook, validator/tests
      - [x] Rework Trouble in the Wilds chain: Millbrook → Temple of the Dawn → Gloomroot Brood → Gloomroot Rune → report to Elder Marlow with explicit completion; add Millbrook arrival scene starting The Temple's Blessing
      - [x] Companion join beats: Elowen in Hearthglen and Brann in Millbrook tied to story dialogue/messages, with placement/recruitment tests
      - [ ] Balance Chapter 1 encounters for expected party sizes (Hero+Elowen early road; Hero+Elowen+Brann for Millbrook/Gloomroot) and verify with EncounterBuilder/tests
    - [ ] Chapter 1 outro scene: play on completing the chapter and unlock/start Chapter 2 instead of auto-starting every chapter from the beginning
    - [ ] Chapter 1 end-to-end verification: character creation → intro → quest chain → outro, plus save/load and visual screenshot smoke test
  - [ ] Chapter 2 — The Dimming Light
    - [ ] Westwatch and Shrine of the First Vow maps, Westwatch Vigil encounter, quest chain, and Dame Ysra/Westwatch/Shrine dialogues; Pip joins at the Shrine of the First Vow (not Hearthglen)
    - [ ] Dawnwarden confrontation, Ward-Crown reveal, and refugee/Blight beats
    - [ ] Chapter 2 outro and transition to Chapter 3
  - [ ] Chapter 3 — The Ironpeaks: Ironhold, Anvil Vigil/Forge Seal, Dain Ironfoot, deep mines, and the dwarven council choice
  - [ ] Chapter 4 — The Sylvanwood: Silvanor, Green Vigil, elven hymn/truth, blighted grove, and Elowen's faith beat
  - [ ] Chapter 5 — The Crown of Alden: capital/refugees, High Priestess Maren, Ward-Crown confrontation, Dame Ysra's choice, and the Old Sanctum
  - [ ] Chapter 6 — The Hollow Throne: return through Gloomroot to the Hollow Deep, Pale Herald, Morvane final battle, seal restoration, and epilogues
- [ ] Major side quests and quest chains (target 20+ side quests with rewards and world impact)
- [ ] Content regions: multiple overworld areas, towns, wilderness, and dungeons
- [ ] Companions: more recruitable companions with personal quests and dialogue
- [ ] Boss encounters and unique monsters (Pathfinder-inspired)
- [ ] Faction/reputation systems and environmental interactions (locks, secret passages, puzzles)

## Milestone 7 — Polish & Release

- [ ] Audio: music, SFX, volume settings
- [ ] Visual effects, transitions, animations
- [ ] Main menu, settings, accessibility options, named save/load management
- [ ] Performance pass and build/packaging for release
- [ ] Finalize documentation and license/attribution audit

## Ongoing

- [ ] Keep `Documentation/` current
- [ ] Keep `Licenses/` current for every generated/downloaded asset
- [ ] Maintain unit test coverage for rules and data loading
- [ ] Keep the README gameplay screenshot (`Documentation/Images/gameplay.png`) refreshed after notable visual/content changes
- [ ] Continuously add story-listed monsters and encounter rosters only from `Documentation/Lore/07-bestiary-priorities.md`, keeping `TASKS.md` synchronized
