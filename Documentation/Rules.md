# Character Rules

Pathfinder Quest uses a data-driven, Pathfinder-inspired character system. Rules definitions live in JSON categories under `PathfinderQuest/Assets/Json/` and are loaded by `GameDataLoader`; all calculations live in `PathfinderQuest/Model/` and are unit-tested.

This is a simplified implementation of Pathfinder concepts (armor items, skills like Lore specializations, and full feat prerequisites are not modeled yet).

## Abilities

`Ability`: Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma.

- Every ability starts at 10.
- An ability **boost** adds +2; an ability **flaw** subtracts 2 (`AbilityScores`).
- Ability modifier = `floor((score - 10) / 2)` (e.g. 12 → +1, 9 → -1, 8 → -1).

## Proficiency

`ProficiencyRank`: `Untrained` (0), `Trained` (+2), `Expert` (+4), `Master` (+6), `Legendary` (+8).

- Proficiency bonus (`Proficiency.GetBonus`) = `0` when untrained; otherwise `level + rank value`.
- At level 1: Trained +3, Expert +5, Master +7, Legendary +9.

## Skills

`Skill`: Acrobatics, Arcana, Athletics, Crafting, Deception, Diplomacy, Intimidation, Lore, Medicine, Nature, Occultism, Performance, Religion, Society, Stealth, Survival, Thievery.

Each skill has a key ability (`SkillAbilities.GetAbility`): Acrobatics/Stealth/Thievery use Dexterity; Arcana/Crafting/Lore/Occultism/Society use Intelligence; Athletics uses Strength; Deception/Diplomacy/Intimidation/Performance use Charisma; Medicine/Nature/Religion/Survival use Wisdom.

## Character Model

`PathfinderCharacter` holds:

- `Name`, `Ancestry`, `Heritage`, `Background`, `Class`, chosen key `Ability` (among the class's `KeyAbilities`).
- `AbilityScores` (final scores after all boosts/flaws).
- `Level` (characters start at level 1).
- `SkillProficiencies` (rank per skill; unspecified skills are Untrained).
- `Feats` (selected/background-granted `FeatDefinition`s).

Computed values:

- **Hit Points** (`MaxHitPoints`) = `max(1, Ancestry.HitPoints + (Class.HitPointsPerLevel + Constitution modifier) × Level)`.
- **Armor Class** = `10 + Dexterity modifier + proficiency bonus of Class.DefenseRank`.
- **Fortitude** = Constitution modifier + proficiency bonus of `Class.Saves.Fortitude`.
- **Reflex** = Dexterity modifier + proficiency bonus of `Class.Saves.Reflex`.
- **Will** = Wisdom modifier + proficiency bonus of `Class.Saves.Will`.
- **Perception** = Wisdom modifier + proficiency bonus of `Class.PerceptionRank`.
- **Skill bonus** (`GetSkillBonus(skill)`) = key ability modifier + proficiency bonus of that skill's rank.

## Data Categories

Each category folder contains `schema.json` and one JSON file per definition (JSON enum values are camelCase strings, e.g. `"strength"`, `"trained"`, `"religion"`).

- `Ancestries/` — `AncestryDefinition`: `id`, `name`, `description`, `hitPoints` (ancestry HP), `size`, `speed` (feet), `abilityBoosts` (fixed abilities), `freeAbilityBoosts` (count of freely chosen ancestry boosts, e.g. Human 2), `abilityFlaws`, `traits`.
- `Heritages/` — `HeritageDefinition`: `id`, `name`, `ancestryId` (must reference an ancestry), `description`.
- `Backgrounds/` — `BackgroundDefinition`: `id`, `name`, `description`, `abilityBoosts` (two fixed abilities), `trainedSkill`, `skillFeatId` (must reference a feat).
- `Feats/` — `FeatDefinition`: `id`, `name`, `description`, `category` (`skill`, `general`, `ancestry`, `class`).
- `Classes/` — `ClassDefinition`: `id`, `name`, `description`, `hitPointsPerLevel`, `keyAbilities` (choose one), `saves` (`fortitude`/`reflex`/`will` ranks), `defenseRank`, `perceptionRank`, `trainedSkillCount`, `classSkills`.

## Character Creation

`CharacterBuilder` builds a level-1 `PathfinderCharacter` from raw creation choices:

- `name`, `ancestryId`, `heritageId`, `backgroundId`, `classId`
- `keyAbility` (must be one of the chosen class's `keyAbilities`)
- `abilityBoosts` — dictionary mapping an `Ability` to the number of ability points allocated to it (stored in save JSON as a camelCase object, e.g. `"abilityBoosts": { "dexterity": 2 }`). Each allocated point adds +2 to that ability; multiple points may go into the same ability, and the total number of points must equal `ancestry.freeAbilityBoosts + 4` (free ancestry points and the 4 free points share one pool). No resulting score may exceed 18.
- `trainedSkills` (exactly `class.trainedSkillCount` choices; distinct; must be class skills and cannot duplicate the background's trained skill)

`CharacterBuilder.Validate(gameData, ...choices...)` returns all validation errors as a list; `CharacterBuilder.Create(gameData, ...choices...)` throws `CharacterValidationException` (with `Errors`) if invalid. Validation checks:

- Required non-empty name; all referenced ancestry/heritage/background/class exist; heritage belongs to the chosen ancestry; the background's `skillFeatId` exists.
- Key ability is valid for the class; the summed ability point count matches `ancestry.freeAbilityBoosts + 4`, all entries are valid abilities, and no count is negative.
- Final ability scores are computed as: base 10, ancestry fixed boosts, ancestry flaws, background boosts, key ability boost, and the allocated ability points. No score may exceed 18 during character creation.
- Trained skill choices are valid class skills, distinct, correct count, and not the background's trained skill.

`PathfinderCharacter` is the single character model used at runtime and in saves — there is no separate build-request DTO. `SaveStore` serializes a `PathfinderCharacter` directly to the compact creation-choice JSON (ids, key ability, derived ability boosts, trained skills) and rebuilds it with `CharacterBuilder` using `GameData` on load.

## Companions & Party

- Companions are authored definitions in `Assets/Json/Companions/` (`CompanionDefinition`: `id`, `name`, `title`, `description`, `recruitDialogue`, plus flattened character choices `ancestryId`, `heritageId`, `backgroundId`, `classId`, `keyAbility`, `abilityBoosts`, `trainedSkills`). `GameDataLoader` builds and validates each companion's `PathfinderCharacter` at load time into `CompanionDefinition.Character`.
- `Party` holds the hero plus recruited companions up to `GameSettings.MaxPartySize` (4). Each companion can be recruited once; `IsFull` blocks further recruits.
- Town NPCs may carry an optional `companionId`. Walking into that NPC triggers recruitment if the companion is not already in the party and the party is not full; otherwise a message is shown. Chapter 1 companion join beats use each NPC's `dialogueId` (Elowen in Hearthglen: `elowen-dawnlight`; Brann in Millbrook: `brann-ironfoot`) so the future companion explains who they are and why they join before recruitment applies and a join message is shown when the dialogue closes. Companions are introduced gradually across the story rather than all being placed in Hearthglen: Elowen joins in Hearthglen, Brann in Millbrook, and Pip at the Shrine of the First Vow (see [Lore/05-story-outline.md](Lore/05-story-outline.md) for the party-acquisition and encounter-balance plan).
- Recruited companion IDs are persisted with the hero in the current named save along with gold, shared inventory items, world position/facing, opened loot points, equipment for all party members, and quest progress (`SaveData`); all references resolve against `GameData` on load. Legacy save files containing only the character object still load with defaults (empty companions/inventory/equipment/quest progress, starting gold, Hearthglen start).

The created character starts at level 1 with the background's trained skill and skill feat plus the chosen class-trained skills. The creation UI shows the point sources from each choice (ancestry fixed boosts/flaws and free points, background boosts, class key ability boost, and the 4 free points) and allocates ability points with +/- controls per attribute.

## Experience, Leveling, and Choices

Level progression lives in `Assets/Json/Progression/progression.json` (`LevelProgressionDefinition`). Each level entry defines the XP threshold (`experience`) and the number of pending feat choices (`featChoices`) and ability/spell choices (`abilityChoices`) granted on reaching that level. `ProgressionRules.AwardExperience` adds XP to a `PathfinderCharacter`, advances its `Level` to the highest threshold reached, and accumulates pending choice counts.

- Winning a normal encounter awards its derived XP (`EncounterDefinition.Experience`, the sum of each enemy count × that monster's `experience` reward) to every current party member. Debug `--fightWith` previews do not award XP.
- `ProgressionRules.GetNextLevelExperience` and `GetLevelForExperience` expose thresholds for UI/status display.
- `PathfinderCharacter.TryChooseFeat(feat)` consumes one pending feat choice and adds a feat not already owned (the background feat is already known).
- `PathfinderCharacter.TryChooseAbility(ability)` consumes one pending ability/spell choice and adds a non-consumable ability not already known; known class abilities and selected abilities combine into `PathfinderCharacter.Abilities`, which `Combatant.FromCharacter` copies for combat.
- Leveling scales all level-dependent values (HP, defense/AC, saves, perception, skill proficiency bonuses) because those calculations use the character's current `Level`.
- Progression is persisted in saves: the hero's level, XP, pending choices, selected feats, and selected abilities live in the `character` object; companion progression is stored in `companionProgress` entries keyed by companion id and restored on load. Legacy saves default to level 1, 0 XP, no pending choices, and no selected extras.
- After returning from a victorious battle (or loading a save with pending choices), the Level Up screen prompts each party member with pending choices to select feats and abilities/spells before continuing.

## Victory, Rewards, Retreat, and Defeat

- **Victory:** when all enemies are defeated, a normal encounter awards its derived XP (sum of enemy count × monster `experience` rewards) to every party member, adds its `gold` to the shared inventory, and adds its `rewardItemIds` items to the shared inventory. Rewards and progression are saved when leaving the victory results screen. Debug `--fightWith` fight sets do not award rewards.
- **Retreat:** the player can choose **Retreat** (`R`) during their turn; the combat ends with `CombatOutcome.Retreated`, awards no XP/gold/items, and returns to the world with the party intact.
- **Defeat:** when all party members fall, no rewards are granted and the results screen offers **Load Last Save** (reloads the current named save from disk, restoring the pre-encounter state) or **Main Menu**. Esc cannot dismiss combat result screens.

## Combat Rules (Core)

The turn-based combat core lives under `PathfinderQuest/Model/Combat/`. Combat abilities/spells, enemy AI, combat UI, monster stat blocks (`Monsters/`), and rewards are implemented. The combat UI is positionless: grid cells/movement are not shown in battle, and encounter fights use `CombatEngine` with `isPositionless: true`, where attack/ability range checks are ignored and movement is disabled. The grid movement core remains available for rules tests and future battlefield gameplay.

### Combatants and initiative

- `Combatant` is the runtime combat state: team (`Party`/`Enemies`), HP, AC, Fortitude/Reflex/Will, Initiative modifier, speed, attacks, grid position, conditions, resistances/weaknesses, enemy sprite id, and current initiative result.
- Encounter enemies are built from `MonsterDefinition` entries in `Assets/Json/Monsters/` (resolved through `EncounterEnemy.Monster` or `monsterId`/name fallback for `--fightWith` sets): HP, AC, saves, initiative modifier, speed, attack bonuses, spell DC, attacks, abilities, AI profile, resistances/weaknesses, and `spriteId` come from the monster data. The combat factory no longer derives enemy stats from encounter danger level.
- `Combatant.FromCharacter(character, team, x, y)` derives a combatant from a `PathfinderCharacter`:
  - HP, AC, saves, Perception (used as initiative modifier), and ancestry speed come from the character.
  - Melee attack bonus = Strength modifier + trained proficiency bonus (`level + 2`). Equipped weapon attacks parse `ItemDefinition.Damage` (e.g. `"1d8 slashing"` → dice `1d8`, type `slashing`) and add the Strength modifier to damage. Without a weapon the combatant uses `Fist` (`1d4`, `bludgeoning`).
- Initiative is `d20 + InitiativeModifier`. Turn order is descending initiative, then descending modifier, then id. The engine tracks round number, active combatant, and actions remaining.

### Turns and actions

- Each turn starts with **3 actions** (Pathfinder 3-action economy).
- `TryMoveActive(x, y)` spends 1 action to move up to `StrideTiles = max(1, SpeedFeet / 5)` tiles on the square grid using 4-direction movement; alive combatants block cells.
- `TryStrike(target, attack)` spends 1 action to attack an adjacent/within-reach target (Manhattan distance ≤ attack `ReachTiles`).
- `TrySpendActions(count)` reserves actions for future general actions/abilities.
- At the start of a turn, `Stunned N` reduces available actions by `N` (to a minimum of 0) and reduces the condition value by 1. At the end of a turn, `Frightened N` decreases by 1.

### Checks, attacks, and damage

- All checks use `d20` and Pathfinder degrees of success: total ≥ DC + 10 is a critical success; ≥ DC is a success; ≤ DC − 10 is a critical failure; otherwise failure. A natural 20 upgrades the degree by one, and a natural 1 downgrades it by one (`CombatEngine.DetermineDegree`).
- Attacks compare `d20 + attack modifier` against effective AC. The first attack in a turn has no penalty; each subsequent attack that turn has a −5 multi-attack penalty (−5, then −10). A hit deals damage; a critical hit doubles the damage total.
- Saves use `RollSave(combatant, save, DC)` with the combatant's Fortitude, Reflex, or Will bonus and the same degree-of-success rules. The result is returned to the caller (spells/abilities will apply its effects).
- `ApplyDamage` reduces HP to a minimum of 0; defeated combatants stop taking turns. The engine reports `Victory` when all enemies are defeated and `Defeat` when the party has no living combatants.
- **Damage types, weaknesses, and resistances:** `CombatEngine.CalculateDamage(target, amount, damageType)` adds matching weakness values to the damage, then subtracts matching resistance values (minimum 0). Matching ignores case and applies to basic strikes and damaging abilities. `TryStrike` and ability results report the adjusted damage actually applied. Monster definitions may declare multiple resistance/weakness entries (e.g. skeletons resist piercing/slashing but are weak to bludgeoning).

### Conditions

`CombatCondition`: `FlatFooted`, `Frightened`, `Prone`, `Sickened`, `Stunned`, `Wounded`, `Clumsy`, `Enfeebled`. Values are stored per combatant (`SetCondition`, `RemoveCondition`, `GetConditionValue`; 0 removes the condition).

Current core effects:

- `FlatFooted`: −2 AC.
- `Prone`: −2 AC (does not stack with FlatFooted) and −2 attack rolls.
- `Frightened N`: −N to attack rolls and saves (status penalty; does not stack with Sickened/Enfeebled — the highest applies); decreases by 1 at end of turn.
- `Sickened N`: −N to attack rolls and saves (same status penalty pool).
- `Enfeebled N`: −N to attack rolls (same pool) and −N damage.
- `Clumsy N`: −N AC and −N Reflex saves.
- `Stunned N`: loses `N` actions at the start of the turn, then `N` decreases by 1.
- `Wounded N`: tracked for future dying/death rules; no automatic effect yet.

## Combat Abilities, Spells, and Consumables

Definitions live in `Assets/Json/Abilities/` (`CombatAbilityDefinition`, see [Data.md](Data.md)). Each ability has an `actionCost` (1–3 actions), a `target` (`enemy`, `ally`, or `self`), a `rangeTiles` limit, and one resolution mode:

- **Attack**: uses the caster's melee/ranged/spell attack bonus (`Combatant.MeleeAttackBonus`, `RangedAttackBonus`, `SpellAttackBonus`; derived from the character's Strength/Dexterity/key ability and trained proficiency in `Combatant.FromCharacter`). Attack abilities suffer the same multi-attack penalty and condition penalties as weapon strikes, increment the turn's attack count, compare against effective AC, and double damage on a critical hit. Conditions in the ability apply on a hit.
- **Save**: rolls the target's Fortitude/Reflex/Will save against the caster's `SpellSaveDC` (derived as `10 + spell attack bonus`). Damage uses Pathfinder basic-save results: critical success = 0 damage, success = half damage (rounded down), failure = full damage, critical failure = double damage. Conditions apply on a failure or critical failure.
- **Automatic**: applies healing (`healDice`/`healBonus`, capped at max HP), direct damage, and conditions without a roll.

`CombatEngine.TryUseAbility(target, ability)` requires the active combatant to have the ability in its `Abilities` list, spends its action cost, and rejects invalid targets (wrong team/self, out of range, dead, or already in a finished combat). `Combatant.FromCharacter` copies the character's class abilities into the combatant.

Consumables are items with `kind: "consumable"` and an `abilityId` pointing at a `CombatAbilityDefinition`. `CombatEngine.TryUseConsumable(target, item, inventory)` validates the action cost and target, removes one item from the shared `Inventory`, spends the ability's action cost, and resolves its effect (for example, a Healing Potion heals an adjacent ally for `1d8+2`).

## Enemy AI Profiles and Action Selection

Enemy combatants use data-driven `EnemyAiProfileDefinition`s from `Assets/Json/AiProfiles/` (see [Data.md](Data.md)), assigned via `Combatant.AiProfile`. `EnemyAi.TakeTurn(engine)` (also exposed as `CombatEngine.RunAiTurn()`) runs the active enemy's turn until it runs out of actions or has no useful action; `EnemyAi.TakeTurn(engine, combatant, profile)` can run a specific profile.

A profile controls action selection:

- `targeting` chooses the primary opposing target: `nearest`, `lowestHitPoints`, or `lowestArmorClass` (ties broken deterministically by distance, HP, and id).
- `basicAttackWeight` scores basic strikes from the combatant's `Attacks`; `abilityWeights` scores known, non-consumable abilities by `abilityId`. The AI picks the highest weight action it can currently afford and reach; ties prefer lower action cost and then a stable key. After each action it reselects using remaining actions, so weighted abilities compete with follow-up basic attacks and the multi-attack penalty.
- Enemy-targeted abilities use the profile's primary target. `ally` healing abilities target the most wounded living ally (including self, by HP percentage) only when someone is wounded; other ally/self abilities target the caster.
- When no action is in range, the AI spends an action moving toward the primary target and tries to stop at `preferredRangeTiles` (capped by its maximum offensive range), choosing a reachable cell via `CombatEngine.GetReachableCells`.
- If `retreatBelowHitPointPercent` is reached (current HP percentage at or below the threshold), the AI prioritizes moving away from all living enemies to the safest reachable cell before falling back to an in-range action or stopping instead of approaching.
- Profiles are validated at load time for valid enums, ranges, weights, duplicate ability ids, at least one action source, and references to loaded `Abilities/` definitions.

## Encounter Builder

`EncounterBuilder` (`PathfinderQuest/Model/Encounters/EncounterBuilder.cs`) builds balanced encounters from the loaded bestiary using party-level XP budgets and role-based group compositions.

- **XP budget:** `EncounterBuilder.GetExperienceBudget(partyLevel, partySize, danger)` = per-character multiplier × party level × party size. Per-character multipliers are Easy 15, Moderate 30, Hard 50, Deadly 75, Impossible 100 (e.g. a 1st-level party of 4 has budgets 60 / 120 / 200 / 300 / 400 XP).
- **Options (`EncounterBuildOptions`):** `PartyLevel` (1–25), `PartySize` (1–10), `Danger`, `Composition`, optional `Environment` substring filter (case-insensitive against monster `environment`), `MaxEnemyCount` (1–25, default 6), optional `MinMonsterLevel`/`MaxMonsterLevel` (default `partyLevel - 2` to `partyLevel + 2`), `AllowUniqueBosses` (unique bosses such as `morvane` are excluded unless true), optional `LoreSkill`, `Id`, `Name`, and `Description`.
- **Compositions:** role slots guide group makeup and are filled in order while budget and enemy capacity allow:
  - `Mixed`: brute/skirmisher/guardian, minion/skirmisher, controller/caster, skirmisher/minion.
  - `Horde`: minion, minion, skirmisher, minion/skirmisher.
  - `Warband`: brute, skirmisher, caster/controller, minion/skirmisher.
  - `Ambush`: skirmisher, skirmisher/controller, caster/controller.
  - `Boss`: boss/guardian, minion/skirmisher, skirmisher/minion, caster/controller.
  - `Pack`: prefers animal/vermin/magical-beast/dragon monsters when available; skirmisher/brute, skirmisher/minion, brute/skirmisher, skirmisher.
- **Selection:** competitive selections are weighted toward monsters closer to the party level and toward variety (already-used monsters get lower weight). A pick adds up to 3 minions, up to 2 skirmishers, or 1 of other roles (swarms are always 1), limited by remaining budget and `MaxEnemyCount`. Duplicate picks merge into one enemy group. After the role slots, eligible composition roles can fill remaining budget/capacity; if no composition role fits but the filter has candidates, the builder falls back to any affordable candidate. If no monster matches the filters/budget, `Build` throws `InvalidOperationException`.
- **Result:** returns a fully populated `EncounterDefinition` with `Enemies` (`MonsterId`, `Monster`, `Name`, `Count`), derived `Experience` (sum of count × monster XP), summed `Gold`, unique merged loot in `RewardItemIds`/`RewardItems`, inferred `LoreSkill` (Nature for animal/vermin/plant/fey, Religion for undead, Society for humanoid/giant/monstrous humanoid, Arcana otherwise), and valid data for `EncounterCombatFactory.Create`. Template-generated variants in `GameData.Monsters` are eligible candidates like any other monster.

## Scripted Scenes

Scripted scenes live in `Assets/Json/Scripts/` (`ScriptedSceneDefinition`, see [Data.md](Data.md)). `ScriptedSceneRunner` executes a scene's ordered steps: `narration` and `dialogue` steps become visual pages, while `setFlag`, `startQuest`, and `completeQuest` steps execute immediately as the runner advances past them. When a scene finishes (or is skipped), its id is recorded in `StoryState` as played. Scene text and quest jumps must form a coherent, consistent, easy-to-understand sequence: establish who the hero is and why they are involved, explain the conflict before sending them to act, keep dialogue consistent with established lore and prior scenes, and make each scene's cause and effect clear rather than presenting disconnected events. All game text — scene narration, NPC dialogue, and quest text — must read like a well-edited novel: natural voices, clear cause and effect, and no repetition or redundant pages that restate facts already given in the intro or a previous line. Establish the hero once, let each character explain only what they know in their own voice, and make every chapter feel like a real place and culture (for Chapter 1, the halfling heartland of the Eastmarch: round doors, burrows, garden plots, generous tables, second breakfasts, and hearth hospitality).

- **StoryState:** in-memory set of boolean flags (`GetFlag`/`SetFlag`), played scene ids (`HasPlayedScene`/`MarkScenePlayed`), and one-shot trigger keys (`HasTriggered`/`MarkTriggered`), plus `AreConditionsMet` for flag/quest-completed/quest-active conditions and `RestoreState`. `PQ.StoryState` is created for each session, restored from the save's `storyFlags`, `playedScenes`, and `triggeredTriggers`, and written back by `GameView.BuildSaveData`; legacy saves default to empty state. Map trigger encounters use `StoryState.HasTriggered`/`MarkTriggered` with keys like `<mapId>:<triggerId>` so one-shot triggers stay consumed across save/load.
- **Runner API:** `CurrentVisualStep`, `CurrentVisualNumber`, `VisualStepCount`, `IsComplete`, `Advance()`, and `SkipToEnd()`. `SkipToEnd` executes any remaining non-visual steps (so flags and quests still apply) and completes the scene.
- **UI:** `SceneScreen` is a full-screen Myra `Panel` widget showing the scene title, portrait (`PQ.PortraitAtlas`), speaker, wrapped narration/dialogue text, page counter (`current / total visual pages`), Continue/Finish and Skip Scene buttons. Clicking the text/speaker/title/page/portrait or pressing Enter, Space, or E advances; Continue becomes Finish on the last visual page; Skip Scene applies remaining steps and returns immediately. Finishing returns to the `GameView` passed to the constructor (the exploration screen) and autosaves the session.
- **Trigger selection:** `SceneTriggerMatcher.FindNextScene(scenes, storyState, questLog, triggerKind, map, quest)` picks the first eligible scene for a trigger event, skipping played one-shot scenes, non-matching map/quest triggers, uncompleted quests for `questCompleted`, and scenes whose conditions fail. On a new game (`!RestoredFromSave`), `PQ.StartSession` creates the `GameView` in Hearthglen and then shows the matching `newGame` scene through `SceneScreen`; finishing the intro marks it played in the save and returns the party to Hearthglen ready to begin.
- **Quest completion:** `QuestLog.CompleteQuest(quest)` marks a quest completed, removes it from active quests, and sets its completed objective count to the full objective count for scene-driven hand-ins.

## Quests and Notifications

- **Initial quest state:** only quests with `startAutomatically` start when a new session begins; currently that is only `talk-to-elder-marlow` ("Talk with Elder Marlow"). `trouble-in-the-wilds`, `temple-blessing`, and `the-dimming-light` start later through unlocks or scripted scenes. Talking to Elder Marlow completes the opening quest (`QuestLog.NotifyNpcTalked(map, npc)` for `talkToNpc` objectives) and starts its resolved `Unlocks` (`trouble-in-the-wilds`). Inspecting a relevant point of interest (such as the Gloomroot Rune) advances `inspectPointOfInterest` objectives through `QuestLog.NotifyPointOfInterestInspected(map, poi)`, called by `GameView.InspectPointOfInterest`.
- **Quest notifications:** `QuestLog` queues explicit Skyrim-style notifications: `'<Quest Name>' started` when a quest is added, `'<Objective Description>' finished` when an intermediate objective completes, and `'<Quest Name>' finished` when the quest completes. Unlocking a follow-up quest queues its `started` notification as well. `GameView` drains these into `QuestNotificationsWidget` (centered stack of dark-backed panels with a 48px font). Messages reveal in queue order — one finishes fading in before the next begins — and when additional messages arrive, visible messages smoothly float upward over 0.8 s first, after which the next queued message fades in below them. Only the topmost message runs its lifetime: once it has reached the top position it stays for 7 seconds and fades out over the final 3 seconds, then the next message floats up to the top and begins its own lifetime. Updates pause while a modal overlay is open and appear once the player returns to exploration. Notifications fire for new quest events (new game starts and quest progress), not retroactively for quests already active in an existing save. `QuestLog.DrainNotifications()` exposes the queued messages for tests and other screens.
- **Quest markers:** `QuestMarkerResolver.Resolve(map, questLog, allMaps)` returns markers for each active quest's current objective: the target NPC or point of interest on that map, matching target-encounter enemies on that map (following actor positions when they move), and overworld location markers toward a target map (interiors resolve to their parent town's location). Exits and doors are not marked. `GameScreen` draws the generated `quest-marker` exclamation sprite above those targets with a pulsing glow halo and animated brightness using the camera transform; the marker itself stays at a fixed position.
- **Quest giver dialogue:** `QuestGiverDialogueResolver.Resolve(map, npc, questLog, completedQuests)` selects what a quest-giver NPC says on repeat talks. A talk that completes a talk objective still uses the NPC's primary dialogue when it is the opening conversation, but a completed quest with a giver shows `giverCompletedLine`. While a giver quest is active, the giver speaks that objective's `giverLine` (falling back to a progress question if absent), so they do not repeat the briefing. After completion, later talks use `giverIdleLine` (falling back to `giverCompletedLine`). `GameView.ShowNpcDialogue` renders the selected line as a one-page dialogue with the NPC's name and portrait.
