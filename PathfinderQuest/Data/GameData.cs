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
	public required IReadOnlyList<MonsterTemplateDefinition> MonsterTemplates { get; init; }
	public required IReadOnlyList<MonsterVariantDefinition> MonsterVariants { get; init; }
	public required IReadOnlyList<EncounterDefinition> Encounters { get; init; }
	public required IReadOnlyList<ItemDefinition> Items { get; init; }
	public required IReadOnlyList<ShopDefinition> Shops { get; init; }
	public required IReadOnlyList<DialogueDefinition> Dialogues { get; init; }
	public required IReadOnlyList<QuestDefinition> Quests { get; init; }
	public required IReadOnlyList<ScriptedSceneDefinition> Scripts { get; init; }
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
		var monsterTemplates = loader.LoadCategory<MonsterTemplateDefinition>("MonsterTemplates");
		var monsterVariants = loader.LoadCategory<MonsterVariantDefinition>("MonsterVariants");
		var encounters = loader.LoadCategory<EncounterDefinition>("Encounters");
		var items = loader.LoadCategory<ItemDefinition>("Items");
		var shops = loader.LoadCategory<ShopDefinition>("Shops");
		var dialogues = loader.LoadCategory<DialogueDefinition>("Dialogues");
		var quests = loader.LoadCategory<QuestDefinition>("Quests");
		var scripts = loader.LoadCategory<ScriptedSceneDefinition>("Scripts");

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
		var monstersById = new Dictionary<string, MonsterDefinition>(StringComparer.Ordinal);
		foreach (var monster in monsters)
		{
			monster.EnsureValid();
			if (!monsterIds.Add(monster.Id))
				throw new InvalidDataException($"Duplicate monster id '{monster.Id}'.");
			if (!monsterNames.Add(monster.Name))
				throw new InvalidDataException($"Duplicate monster name '{monster.Name}'.");
			monstersById[monster.Id] = monster;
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

		var templateIds = new HashSet<string>(StringComparer.Ordinal);
		var templatesById = new Dictionary<string, MonsterTemplateDefinition>(StringComparer.Ordinal);
		foreach (var template in monsterTemplates)
		{
			template.EnsureValid();
			if (!templateIds.Add(template.Id))
				throw new InvalidDataException($"Duplicate monster template id '{template.Id}'.");
			var addedAbilities = new List<CombatAbilityDefinition>();
			foreach (var abilityId in template.AbilityIdsAdd)
			{
				if (!abilitiesById.TryGetValue(abilityId, out var ability))
					throw new InvalidDataException($"Monster template '{template.Id}' references unknown ability '{abilityId}'.");
				addedAbilities.Add(ability);
			}
			template.AbilitiesAdded = addedAbilities.ToArray();
			if (!string.IsNullOrWhiteSpace(template.AiProfileOverride) && !aiProfilesById.ContainsKey(template.AiProfileOverride))
				throw new InvalidDataException($"Monster template '{template.Id}' references unknown AI profile '{template.AiProfileOverride}'.");
			templatesById[template.Id] = template;
		}

		var variantIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var variant in monsterVariants)
		{
			variant.EnsureValid();
			if (!variantIds.Add(variant.Id) || monsterIds.Contains(variant.Id))
				throw new InvalidDataException($"Duplicate monster/variant id '{variant.Id}'.");
			if (!monstersById.ContainsKey(variant.BaseMonsterId))
				throw new InvalidDataException($"Monster variant '{variant.Id}' references unknown base monster '{variant.BaseMonsterId}'.");
			if (!templatesById.ContainsKey(variant.TemplateId))
				throw new InvalidDataException($"Monster variant '{variant.Id}' references unknown template '{variant.TemplateId}'.");
		}

		foreach (var monster in monsters)
			ResolveMonsterReferences(monster, abilitiesById, aiProfilesById, itemsById);

		var allMonsters = monsters.ToList();
		foreach (var variant in monsterVariants)
		{
			var baseMonster = monstersById[variant.BaseMonsterId];
			var template = templatesById[variant.TemplateId];
			var variantMonster = BuildVariantMonster(variant, baseMonster, template);
			variantMonster.EnsureValid();
			if (!monsterIds.Add(variantMonster.Id))
				throw new InvalidDataException($"Duplicate monster variant id '{variantMonster.Id}'.");
			if (!monsterNames.Add(variantMonster.Name))
				throw new InvalidDataException($"Duplicate monster name '{variantMonster.Name}'.");
			ResolveMonsterReferences(variantMonster, abilitiesById, aiProfilesById, itemsById);
			monstersById[variantMonster.Id] = variantMonster;
			allMonsters.Add(variantMonster);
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
					if (!allMonsters.Any(candidate => string.Equals(candidate.Id, enemyGroup.MonsterId, StringComparison.Ordinal)))
						throw new InvalidDataException($"Encounter '{encounter.Id}' references unknown monster '{enemyGroup.MonsterId}'.");
					monster = allMonsters.Single(candidate => string.Equals(candidate.Id, enemyGroup.MonsterId, StringComparison.Ordinal));
				}
				else
				{
					monster = allMonsters.FirstOrDefault(candidate => string.Equals(candidate.Name, enemyGroup.Name, StringComparison.OrdinalIgnoreCase));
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
		var questsById = new Dictionary<string, QuestDefinition>(StringComparer.Ordinal);
		foreach (var quest in quests)
		{
			if (!questIds.Add(quest.Id))
				throw new InvalidDataException($"Duplicate quest id '{quest.Id}'.");
			quest.EnsureValid(maps, encounters);
			questsById[quest.Id] = quest;
		}

		foreach (var quest in quests)
		{
			var unlocks = new List<QuestDefinition>();
			foreach (var unlockId in quest.UnlocksQuestIds)
			{
				if (!questsById.TryGetValue(unlockId, out var unlockedQuest))
					throw new InvalidDataException($"Quest '{quest.Id}' references unknown unlock quest '{unlockId}'.");
				unlocks.Add(unlockedQuest);
			}
			quest.Unlocks = unlocks.ToArray();
		}

		var scriptIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var script in scripts)
		{
			script.EnsureValid();
			if (!scriptIds.Add(script.Id))
				throw new InvalidDataException($"Duplicate scripted scene id '{script.Id}'.");

			if (script.Trigger.Kind == SceneTriggerKind.MapEntered)
			{
				script.Trigger.Map = maps.FirstOrDefault(map => string.Equals(map.Id, script.Trigger.MapId, StringComparison.Ordinal))
					?? throw new InvalidDataException($"Scripted scene '{script.Id}' references unknown trigger map '{script.Trigger.MapId}'.");
			}
			else if (script.Trigger.Kind == SceneTriggerKind.QuestCompleted)
			{
				script.Trigger.Quest = quests.FirstOrDefault(quest => string.Equals(quest.Id, script.Trigger.QuestId, StringComparison.Ordinal))
					?? throw new InvalidDataException($"Scripted scene '{script.Id}' references unknown trigger quest '{script.Trigger.QuestId}'.");
			}

			foreach (var condition in script.Conditions)
			{
				if (condition.Kind == SceneConditionKind.QuestCompleted || condition.Kind == SceneConditionKind.QuestActive)
				{
					condition.Quest = quests.FirstOrDefault(quest => string.Equals(quest.Id, condition.QuestId, StringComparison.Ordinal))
						?? throw new InvalidDataException($"Scripted scene '{script.Id}' condition references unknown quest '{condition.QuestId}'.");
				}
			}

			foreach (var step in script.Steps)
			{
				if (step.Kind == SceneStepKind.StartQuest || step.Kind == SceneStepKind.CompleteQuest)
				{
					step.Quest = quests.FirstOrDefault(quest => string.Equals(quest.Id, step.QuestId, StringComparison.Ordinal))
						?? throw new InvalidDataException($"Scripted scene '{script.Id}' step references unknown quest '{step.QuestId}'.");
				}
			}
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
			Monsters = allMonsters,
			MonsterTemplates = monsterTemplates,
			MonsterVariants = monsterVariants,
			Encounters = encounters,
			Items = items,
			Shops = shops,
			Dialogues = dialogues,
			Quests = quests,
			Scripts = scripts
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

	private static void ResolveMonsterReferences(
		MonsterDefinition monster,
		Dictionary<string, CombatAbilityDefinition> abilitiesById,
		Dictionary<string, EnemyAiProfileDefinition> aiProfilesById,
		Dictionary<string, ItemDefinition> itemsById)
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

	private static MonsterDefinition BuildVariantMonster(
		MonsterVariantDefinition variant,
		MonsterDefinition baseMonster,
		MonsterTemplateDefinition template)
	{
		return new MonsterDefinition
		{
			Id = variant.Id,
			Name = string.IsNullOrWhiteSpace(variant.Name)
				? template.NameFormat.Replace("{name}", baseMonster.Name, StringComparison.Ordinal)
				: variant.Name,
			Description = string.IsNullOrWhiteSpace(variant.Description)
				? $"{baseMonster.Description} {template.Description}"
				: variant.Description,
			Family = baseMonster.Family,
			Type = template.TypeOverride ?? baseMonster.Type,
			Role = template.RoleOverride ?? baseMonster.Role,
			Level = Math.Clamp(baseMonster.Level + template.LevelDelta, 1, 25),
			MaxHitPoints = Math.Max(1, (int)Math.Round(baseMonster.MaxHitPoints * template.HitPointMultiplier, MidpointRounding.AwayFromZero)),
			ArmorClass = Math.Max(1, baseMonster.ArmorClass + template.ArmorClassDelta),
			Fortitude = baseMonster.Fortitude,
			Reflex = baseMonster.Reflex,
			Will = baseMonster.Will,
			InitiativeModifier = baseMonster.InitiativeModifier,
			SpeedFeet = baseMonster.SpeedFeet,
			MeleeAttackBonus = Math.Max(0, baseMonster.MeleeAttackBonus + template.AttackBonusDelta),
			RangedAttackBonus = Math.Max(0, baseMonster.RangedAttackBonus + template.AttackBonusDelta),
			SpellAttackBonus = Math.Max(0, baseMonster.SpellAttackBonus + template.AttackBonusDelta),
			SpellSaveDC = baseMonster.SpellSaveDC,
			Traits = baseMonster.Traits
				.Concat(template.TraitsAdd)
				.Where(trait => !string.IsNullOrWhiteSpace(trait))
				.Distinct(StringComparer.Ordinal)
				.ToArray(),
			Attacks = baseMonster.Attacks
				.Select(attack => new MonsterAttackDefinition
				{
					Name = attack.Name,
					AttackBonus = Math.Max(0, attack.AttackBonus + template.AttackBonusDelta),
					DamageDice = attack.DamageDice,
					DamageBonus = Math.Max(0, attack.DamageBonus + template.DamageBonusDelta),
					DamageType = attack.DamageType,
					ReachTiles = attack.ReachTiles
				})
				.ToArray(),
			AbilityIds = baseMonster.AbilityIds
				.Concat(template.AbilityIdsAdd)
				.Where(abilityId => !string.IsNullOrWhiteSpace(abilityId))
				.Distinct(StringComparer.Ordinal)
				.ToArray(),
			Resistances = MergeDamageAdjustments(baseMonster.Resistances, template.ResistancesAdd),
			Weaknesses = MergeDamageAdjustments(baseMonster.Weaknesses, template.WeaknessesAdd),
			Gold = Math.Max(0, (int)Math.Round(baseMonster.Gold * template.GoldMultiplier, MidpointRounding.AwayFromZero)),
			Experience = Math.Max(1, (int)Math.Round(baseMonster.Experience * template.ExperienceMultiplier, MidpointRounding.AwayFromZero)),
			LootItemIds = baseMonster.LootItemIds.ToArray(),
			AiProfileId = string.IsNullOrWhiteSpace(template.AiProfileOverride) ? baseMonster.AiProfileId : template.AiProfileOverride,
			SpriteId = variant.SpriteId,
			Environment = string.IsNullOrWhiteSpace(variant.Environment) ? baseMonster.Environment : variant.Environment
		};
	}

	private static MonsterDamageAdjustment[] MergeDamageAdjustments(
		IReadOnlyList<MonsterDamageAdjustment> baseAdjustments,
		IReadOnlyList<MonsterDamageAdjustment> additions)
	{
		var merged = baseAdjustments.ToList();
		foreach (var addition in additions)
		{
			var index = merged.FindIndex(existing => string.Equals(existing.DamageType, addition.DamageType, StringComparison.OrdinalIgnoreCase));
			if (index < 0)
			{
				merged.Add(new MonsterDamageAdjustment { DamageType = addition.DamageType, Value = addition.Value });
			}
			else
			{
				merged[index] = new MonsterDamageAdjustment
				{
					DamageType = merged[index].DamageType,
					Value = merged[index].Value + addition.Value
				};
			}
		}
		return merged.ToArray();
	}
}
