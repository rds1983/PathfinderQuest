# Pathfinder Quest — Tasks & Roadmap

Work top to bottom unless priorities change. After a task is confirmed finished, remaining tasks may be reorganized freely.

`[ ]` todo · `[~]` in progress · `[x]` done (only after developer confirmation)

## Milestone 0 — Project Foundation

- [x] Create `PathfinderQuest.slnx` with `PathfinderQuest` (MonoGame, .NET 10, C#) and `PathfinderQuest.Tests` (xUnit)
- [x] Configure NLog (console + file targets) and wire it into the game startup
- [x] Integrate Myra UI and XNAssets binary asset manager pointed at `PathfinderQuest/Assets/Binary`
- [x] Implement JSON data loading from `PathfinderQuest/Assets/Json` with schema validation and unit tests
- [x] Create `Licenses/` conventions and record dependency licenses (MonoGame, Myra, XNAssets, NLog, JsonSchema.Net); document asset folder conventions in `Documentation/`
- [x] Produce first placeholder/generated art and audio assets and record their licenses/attribution in `Licenses/`

## Milestone 1 — First Playable: Hero Moves in the First Town (Early Priority)

Goal: launch the game and walk the hero around the first town.

- [x] Game window, fixed-timestep loop, 2D camera
- [x] Tile-based town map loaded from JSON data
- [x] Hero sprite with 4-direction idle/walk animation
- [x] Keyboard/gamepad movement with tile/object collision
- [x] First town layout: buildings, props, NPCs, exits, boundaries
- [x] Final Milestone 1 check: review movement/collision test coverage and build/run docs

## Milestone 2 — Pathfinder Character Creation & Party

- [x] Pathfinder character model: ability scores, ancestry, heritage, background, class, skills, feats, proficiency, HP, AC, saves
- [x] Character creation rules and validation with unit tests
- [x] Myra UI for creating the player's main hero
- [x] Companion authoring (designed by us) and recruitment events
- [ ] Party management UI, maximum party size 4

## Milestone 3 — World Exploration

- [ ] Map system: tile maps, triggers, doors, map transitions
- [ ] Overworld with travel, random/scripted encounters, points of interest
- [ ] Multiple cities and towns with interiors, shops, inns, NPCs
- [ ] Dungeons with rooms, corridors, chests, traps, boss rooms
- [ ] Dialogue system and NPC interaction
- [ ] Quest system, objectives, journal
- [ ] Inventory, equipment, loot, gold, shops
- [ ] Save/load system

## Milestone 4 — Turn-Based Pathfinder Combat

- [ ] Encounter state machine: initiative, turn order, 3-action economy, grid movement, attacks, AC, saves, damage, conditions
- [ ] Combat abilities, spells, consumables from JSON data
- [ ] Enemy AI profiles and action selection
- [ ] Combat UI (Myra): turn order, action bar, target selection, combat log
- [ ] XP, leveling, feat/spell selection
- [ ] Victory/defeat, rewards, retreat, party defeat handling
- [ ] Unit tests for combat rules

## Milestone 5 — Monster Diversity (Major Pillar: Huge Bestiary)

Goal: hundreds of distinct enemies, not a handful.

- [ ] Data-driven monster schema: id, family/type, traits, level, stats, actions, abilities, resistances/weaknesses, loot, AI, sprite, environment
- [ ] Monster templates and variants: elite, young, swarm, template-adjusted, themed variants
- [ ] Content pipeline and validator/tests: every monster loads, references resolve, unique ids, valid sprites, distinct names
- [ ] Broad creature-type coverage: aberrations, animals, beasts, constructs, dragons, elementals, fey, fiends, giants, humanoids, magical beasts, monstrous humanoids, oozes, outsiders, plants, undead, vermin
- [ ] Level, environment, and encounter-role spread (minions, skirmishers, brutes, casters, bosses)
- [ ] Generated enemy sprites and visual variety (palette swaps/pixel-art variants where sensible)
- [ ] Encounter builder using level budgets and group compositions
- [ ] Continuous bestiary expansion tracked as recurring tasks

## Milestone 6 — Content & World Building

- [ ] Main story, side quests, quest chains
- [ ] More towns, overworld regions, and dungeons
- [ ] More recruitable companions with personal quests
- [ ] Boss encounters and unique monsters
- [ ] Faction/reputation and environmental interactions (locks, secret passages, puzzles)

## Milestone 7 — Polish & Release

- [ ] Audio: music, SFX, volume settings
- [ ] Visual effects, transitions, animations
- [ ] Main menu, settings, accessibility options, multiple save slots
- [ ] Performance pass and build/packaging for release
- [ ] Finalize documentation and license/attribution audit

## Ongoing

- [ ] Keep `Documentation/` current
- [ ] Keep `Licenses/` current for every generated/downloaded asset
- [ ] Maintain unit test coverage for rules and data loading
- [ ] Keep the README gameplay screenshot (`Documentation/Images/gameplay.png`) refreshed after notable visual/content changes
