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

Character creation rules (applying boosts/flaws, choosing skills/feats, validation) are built on these definitions in a later task.
