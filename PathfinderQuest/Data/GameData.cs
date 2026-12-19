using PathfinderQuest.Model;

namespace PathfinderQuest.Data;

public sealed record GameData
{
	public required GameSettings Settings { get; init; }
	public required IReadOnlyList<GameMap> Maps { get; init; }
	public required IReadOnlyList<AncestryDefinition> Ancestries { get; init; }
	public required IReadOnlyList<HeritageDefinition> Heritages { get; init; }
	public required IReadOnlyList<BackgroundDefinition> Backgrounds { get; init; }
	public required IReadOnlyList<FeatDefinition> Feats { get; init; }
	public required IReadOnlyList<ClassDefinition> Classes { get; init; }
	public required LevelProgressionDefinition Progression { get; init; }
	public required IReadOnlyList<CombatAbilityDefinition> Abilities { get; init; }
	public required IReadOnlyList<EnemyAiProfileDefinition> AiProfiles { get; init; }
	public required IReadOnlyList<SkillDefinition> Skills { get; init; }
	public required IReadOnlyList<CompanionDefinition> Companions { get; init; }
	public required IReadOnlyList<MonsterDefinition> Monsters { get; init; }
	public required IReadOnlyList<EncounterDefinition> Encounters { get; init; }
	public required IReadOnlyList<ItemDefinition> Items { get; init; }
	public required IReadOnlyList<ShopDefinition> Shops { get; init; }
	public required IReadOnlyList<DialogueDefinition> Dialogues { get; init; }
	public required IReadOnlyList<QuestDefinition> Quests { get; init; }
}

public static class GameDataLoader
{
	public static GameData Load(JsonDataLoader loader)
	{
		ArgumentNullException.ThrowIfNull(loader);

		var settings = loader.LoadCategory<GameSettings>("Config");
		if (settings.Count != 1)
			throw new InvalidDataException($"Expected exactly one Config data file, found {settings.Count}.");

		var maps = loader.LoadCategory<GameMap>("Maps");
		foreach (var map in maps)
			map.EnsureValid();

		var ancestries = loader.LoadCategory<AncestryDefinition>("Ancestries");
		var heritages = loader.LoadCategory<HeritageDefinition>("Heritages");
		var backgrounds = loader.LoadCategory<BackgroundDefinition>("Backgrounds");
		var feats = loader.LoadCategory<FeatDefinition>("Feats");
		var classes = loader.LoadCategory<ClassDefinition>("Classes");
		var progressionList = loader.LoadCategory<LevelProgressionDefinition>("Progression");
		if (progressionList.Count != 1)
			throw new InvalidDataException($"Expected exactly one Progression data file, found {progressionList.Count}.");
		var progression = progressionList[0];
		progression.EnsureValid();
		var abilities = loader.LoadCategory<CombatAbilityDefinition>("Abilities");
		var aiProfiles = loader.LoadCategory<EnemyAiProfileDefinition>("AiProfiles");
		var skills = loader.LoadCategory<SkillDefinition>("Skills");
		var companions = loader.LoadCategory<CompanionDefinition>("Companions");
		var monsters = loader.LoadCategory<MonsterDefinition>("Monsters");
		var encounters = loader.LoadCategory<EncounterDefinition>("Encounters");
		var items = loader.LoadCategory<ItemDefinition>("Items");
		var shops = loader.LoadCategory<ShopDefinition>("Shops");
		var dialogues = loader.LoadCategory<DialogueDefinition>("Dialogues");
		var quests = loader.LoadCategory<QuestDefinition>("Quests");

		var encounterIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var encounter in encounters)
		{
			encounter.EnsureValid();
			if (!encounterIds.Add(encounter.Id))
				throw new InvalidDataException($"Duplicate encounter id '{encounter.Id}'.");
		}

		var abilityIds = new HashSet<string>(StringComparer.Ordinal);
		var abilitiesById = new Dictionary<string, CombatAbilityDefinition>(StringComparer.Ordinal);
		foreach (var ability in abilities)
		{
			ability.EnsureValid();
			if (!abilityIds.Add(ability.Id))
				throw new InvalidDataException($"Duplicate combat ability id '{ability.Id}'.");
			abilitiesById[ability.Id] = ability;
		}

		var aiProfileIds = new HashSet<string>(StringComparer.Ordinal);
		var aiProfilesById = new Dictionary<string, EnemyAiProfileDefinition>(StringComparer.Ordinal);
		foreach (var profile in aiProfiles)
		{
			profile.EnsureValid();
			if (!aiProfileIds.Add(profile.Id))
				throw new InvalidDataException($"Duplicate enemy AI profile id '{profile.Id}'.");
			aiProfilesById[profile.Id] = profile;
			foreach (var abilityWeight in profile.AbilityWeights)
			{
				if (!abilitiesById.ContainsKey(abilityWeight.AbilityId))
					throw new InvalidDataException($"Enemy AI profile '{profile.Id}' references unknown ability '{abilityWeight.AbilityId}'.");
			}
		}

		var monsterIds = new HashSet<string>(StringComparer.Ordinal);
		var monsterNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var monster in monsters)
		{
			monster.EnsureValid();
			if (!monsterIds.Add(monster.Id))
				throw new InvalidDataException($"Duplicate monster id '{monster.Id}'.");
			if (!monsterNames.Add(monster.Name))
				throw new InvalidDataException($"Duplicate monster name '{monster.Name}'.");
		}

		foreach (var characterClass in classes)
		{
			var classAbilities = new List<CombatAbilityDefinition>();
			foreach (var abilityId in characterClass.AbilityIds)
			{
				if (!abilitiesById.TryGetValue(abilityId, out var ability))
					throw new InvalidDataException($"Class '{characterClass.Id}' references unknown ability '{abilityId}'.");
				classAbilities.Add(ability);
			}

			characterClass.Abilities = classAbilities.ToArray();
		}

		var itemIds = new HashSet<string>(StringComparer.Ordinal);
		var itemsById = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
		foreach (var item in items)
		{
			item.EnsureValid();
			if (!itemIds.Add(item.Id))
				throw new InvalidDataException($"Duplicate item id '{item.Id}'.");
			itemsById[item.Id] = item;
			if (item.Kind == ItemKind.Consumable)
			{
				if (!abilitiesById.TryGetValue(item.AbilityId, out var ability))
					throw new InvalidDataException($"Consumable item '{item.Id}' references unknown ability '{item.AbilityId}'.");
				item.Ability = ability;
			}
		}

		foreach (var monster in monsters)
		{
			var monsterAbilities = new List<CombatAbilityDefinition>();
			foreach (var abilityId in monster.AbilityIds)
			{
				if (!abilitiesById.TryGetValue(abilityId, out var ability))
					throw new InvalidDataException($"Monster '{monster.Id}' references unknown ability '{abilityId}'.");
				monsterAbilities.Add(ability);
			}
			monster.Abilities = monsterAbilities.ToArray();

			if (!aiProfilesById.TryGetValue(monster.AiProfileId, out var aiProfile))
				throw new InvalidDataException($"Monster '{monster.Id}' references unknown AI profile '{monster.AiProfileId}'.");
			monster.AiProfile = aiProfile;

			var lootItems = new List<ItemDefinition>();
			foreach (var itemId in monster.LootItemIds)
			{
				if (!itemsById.TryGetValue(itemId, out var lootItem))
					throw new InvalidDataException($"Monster '{monster.Id}' references unknown loot item '{itemId}'.");
				lootItems.Add(lootItem);
			}
			monster.LootItems = lootItems.ToArray();
		}

		foreach (var encounter in encounters)
		{
			var rewardItems = new List<ItemDefinition>();
			foreach (var itemId in encounter.RewardItemIds)
			{
				if (!itemsById.TryGetValue(itemId, out var rewardItem))
					throw new InvalidDataException($"Encounter '{encounter.Id}' references unknown reward item '{itemId}'.");
				rewardItems.Add(rewardItem);
			}
			encounter.RewardItems = rewardItems.ToArray();

			foreach (var enemyGroup in encounter.Enemies)
			{
				MonsterDefinition monster = null;
				if (!string.IsNullOrWhiteSpace(enemyGroup.MonsterId))
				{
					if (!monsterIds.Contains(enemyGroup.MonsterId))
						throw new InvalidDataException($"Encounter '{encounter.Id}' references unknown monster '{enemyGroup.MonsterId}'.");
					monster = monsters.Single(candidate => string.Equals(candidate.Id, enemyGroup.MonsterId, StringComparison.Ordinal));
				}
				else
				{
					monster = monsters.FirstOrDefault(candidate => string.Equals(candidate.Name, enemyGroup.Name, StringComparison.OrdinalIgnoreCase));
				}

				if (monster is null)
					throw new InvalidDataException($"Encounter '{encounter.Id}' enemy '{enemyGroup.Name}' has no matching monster definition.");
				enemyGroup.Monster = monster;
			}
		}

		var shopIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var shop in shops)
		{
			shop.EnsureValid();
			if (!shopIds.Add(shop.Id))
				throw new InvalidDataException($"Duplicate shop id '{shop.Id}'.");
		}

		var dialogueIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var dialogue in dialogues)
		{
			if (!dialogueIds.Add(dialogue.Id))
				throw new InvalidDataException($"Duplicate dialogue id '{dialogue.Id}'.");
			dialogue.EnsureValid();
		}

		var questIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var quest in quests)
		{
			if (!questIds.Add(quest.Id))
				throw new InvalidDataException($"Duplicate quest id '{quest.Id}'.");
			quest.EnsureValid(maps, encounters);
		}

		var result = new GameData
		{
			Settings = settings[0],
			Maps = maps,
			Ancestries = ancestries,
			Heritages = heritages,
			Backgrounds = backgrounds,
			Feats = feats,
			Classes = classes,
			Progression = progression,
			Abilities = abilities,
			AiProfiles = aiProfiles,
			Skills = skills,
			Companions = companions,
			Monsters = monsters,
			Encounters = encounters,
			Items = items,
			Shops = shops,
			Dialogues = dialogues,
			Quests = quests
		};

		foreach (var companion in companions)
		{
			try
			{
				companion.Character = CharacterBuilder.Create(
					result,
					companion.Name,
					companion.AncestryId,
					companion.HeritageId,
					companion.BackgroundId,
					companion.ClassId,
					companion.KeyAbility,
					companion.AbilityBoosts,
					companion.TrainedSkills);
			}
			catch (CharacterValidationException ex)
			{
				throw new InvalidDataException($"Companion '{companion.Id}' is invalid: {string.Join(" ", ex.Errors)}");
			}
		}

		foreach (var map in maps)
		{
			var seenCompanions = new HashSet<string>(StringComparer.Ordinal);
			foreach (var npc in map.Npcs)
			{
				if (string.IsNullOrWhiteSpace(npc.CompanionId))
					continue;

				if (!companions.Any(companion => companion.Id == npc.CompanionId))
					throw new InvalidDataException($"Map '{map.Id}' npc '{npc.Id}' references unknown companion '{npc.CompanionId}'.");
				if (!seenCompanions.Add(npc.CompanionId))
					throw new InvalidDataException($"Map '{map.Id}' places companion '{npc.CompanionId}' more than once.");
			}
		}

		return result;
	}
}
