using PathfinderQuest.Data;

namespace PathfinderQuest.Model;

public enum EncounterComposition
{
	Mixed,
	Horde,
	Warband,
	Ambush,
	Boss,
	Pack
}

public sealed class EncounterBuildOptions
{
	public int PartyLevel { get; init; } = 1;
	public int PartySize { get; init; } = 4;
	public DangerLevel Danger { get; init; } = DangerLevel.Moderate;
	public EncounterComposition Composition { get; init; } = EncounterComposition.Mixed;
	public string Environment { get; init; } = string.Empty;
	public int MaxEnemyCount { get; init; } = 6;
	public int? MinMonsterLevel { get; init; }
	public int? MaxMonsterLevel { get; init; }
	public bool AllowUniqueBosses { get; init; }
	public Skill? LoreSkill { get; init; }
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;

	internal void EnsureValid()
	{
		if (PartyLevel < 1 || PartyLevel > 25)
			throw new ArgumentOutOfRangeException(nameof(PartyLevel), "PartyLevel must be between 1 and 25.");
		if (PartySize < 1 || PartySize > 10)
			throw new ArgumentOutOfRangeException(nameof(PartySize), "PartySize must be between 1 and 10.");
		if (!Enum.IsDefined(typeof(DangerLevel), Danger))
			throw new ArgumentOutOfRangeException(nameof(Danger), "Danger must be a valid danger level.");
		if (!Enum.IsDefined(typeof(EncounterComposition), Composition))
			throw new ArgumentOutOfRangeException(nameof(Composition), "Composition must be a valid composition.");
		if (MaxEnemyCount < 1 || MaxEnemyCount > 25)
			throw new ArgumentOutOfRangeException(nameof(MaxEnemyCount), "MaxEnemyCount must be between 1 and 25.");
		if (MinMonsterLevel.HasValue && MinMonsterLevel.Value < 0)
			throw new ArgumentOutOfRangeException(nameof(MinMonsterLevel), "MinMonsterLevel cannot be negative.");
		if (MaxMonsterLevel.HasValue && MaxMonsterLevel.Value < 0)
			throw new ArgumentOutOfRangeException(nameof(MaxMonsterLevel), "MaxMonsterLevel cannot be negative.");
		var minDefault = Math.Max(0, PartyLevel - 2);
		var maxDefault = PartyLevel + 2;
		if ((MinMonsterLevel ?? minDefault) > (MaxMonsterLevel ?? maxDefault))
			throw new ArgumentException("MinMonsterLevel cannot exceed MaxMonsterLevel.");
	}
}

public static class EncounterBuilder
{
	private static readonly Dictionary<EncounterComposition, MonsterRole[][]> CompositionSlots = new()
	{
		[EncounterComposition.Mixed] = new[]
		{
			new[] { MonsterRole.Brute, MonsterRole.Skirmisher, MonsterRole.Guardian },
			new[] { MonsterRole.Minion, MonsterRole.Skirmisher },
			new[] { MonsterRole.Controller, MonsterRole.Caster },
			new[] { MonsterRole.Skirmisher, MonsterRole.Minion }
		},
		[EncounterComposition.Horde] = new[]
		{
			new[] { MonsterRole.Minion },
			new[] { MonsterRole.Minion },
			new[] { MonsterRole.Skirmisher },
			new[] { MonsterRole.Minion, MonsterRole.Skirmisher }
		},
		[EncounterComposition.Warband] = new[]
		{
			new[] { MonsterRole.Brute },
			new[] { MonsterRole.Skirmisher },
			new[] { MonsterRole.Caster, MonsterRole.Controller },
			new[] { MonsterRole.Minion, MonsterRole.Skirmisher }
		},
		[EncounterComposition.Ambush] = new[]
		{
			new[] { MonsterRole.Skirmisher },
			new[] { MonsterRole.Skirmisher, MonsterRole.Controller },
			new[] { MonsterRole.Caster, MonsterRole.Controller }
		},
		[EncounterComposition.Boss] = new[]
		{
			new[] { MonsterRole.Boss, MonsterRole.Guardian },
			new[] { MonsterRole.Minion, MonsterRole.Skirmisher },
			new[] { MonsterRole.Skirmisher, MonsterRole.Minion },
			new[] { MonsterRole.Caster, MonsterRole.Controller }
		},
		[EncounterComposition.Pack] = new[]
		{
			new[] { MonsterRole.Skirmisher, MonsterRole.Brute },
			new[] { MonsterRole.Skirmisher, MonsterRole.Minion },
			new[] { MonsterRole.Brute, MonsterRole.Skirmisher },
			new[] { MonsterRole.Skirmisher }
		}
	};

	public static int GetExperienceBudget(int partyLevel, int partySize, DangerLevel danger)
	{
		if (partyLevel < 1 || partyLevel > 25)
			throw new ArgumentOutOfRangeException(nameof(partyLevel), "Party level must be between 1 and 25.");
		if (partySize < 1 || partySize > 10)
			throw new ArgumentOutOfRangeException(nameof(partySize), "Party size must be between 1 and 10.");
		var perCharacter = danger switch
		{
			DangerLevel.Easy => 15,
			DangerLevel.Moderate => 30,
			DangerLevel.Hard => 50,
			DangerLevel.Deadly => 75,
			DangerLevel.Impossible => 100,
			_ => throw new ArgumentOutOfRangeException(nameof(danger), "Danger must be a valid danger level.")
		};
		return perCharacter * partyLevel * partySize;
	}

	public static EncounterDefinition Build(GameData data, EncounterBuildOptions options, Random random = null)
	{
		ArgumentNullException.ThrowIfNull(data);
		ArgumentNullException.ThrowIfNull(options);
		options.EnsureValid();
		var rng = random ?? new Random();
		var budget = GetExperienceBudget(options.PartyLevel, options.PartySize, options.Danger);
		var minLevel = options.MinMonsterLevel ?? Math.Max(0, options.PartyLevel - 2);
		var maxLevel = options.MaxMonsterLevel ?? options.PartyLevel + 2;
		var environment = string.IsNullOrWhiteSpace(options.Environment) ? null : options.Environment.Trim();

		var candidates = data.Monsters
			.Where(monster => monster.Level >= minLevel && monster.Level <= maxLevel)
			.Where(monster => environment is null || monster.Environment.Contains(environment, StringComparison.OrdinalIgnoreCase))
			.Where(monster => options.AllowUniqueBosses || !IsUniqueBoss(monster))
			.ToList();
		if (candidates.Count == 0)
			throw new InvalidOperationException("No monsters match the requested level and environment filters.");

		var compositionCandidates = candidates;
		if (options.Composition == EncounterComposition.Pack)
		{
			var packCandidates = candidates.Where(IsPackMonster).ToList();
			if (packCandidates.Count > 0)
				compositionCandidates = packCandidates;
		}

		var slots = CompositionSlots[options.Composition];
		var selected = new List<SelectedGroup>();
		var remainingBudget = budget;
		var enemyCount = 0;

		bool TryAddGroup(MonsterRole[] allowedRoles, IReadOnlyList<MonsterDefinition> pool, bool fallbackToAny = false)
		{
			if (enemyCount >= options.MaxEnemyCount || remainingBudget <= 0)
				return false;
			var allowed = allowedRoles is null ? null : new HashSet<MonsterRole>(allowedRoles);
			var matching = pool
				.Where(monster => allowed is null || allowed.Contains(monster.Role))
				.Where(monster => monster.Experience <= remainingBudget)
				.ToList();
			if (matching.Count == 0 && fallbackToAny)
			{
				matching = pool
					.Where(monster => monster.Experience <= remainingBudget)
					.ToList();
			}
			if (matching.Count == 0)
				return false;

			var weights = matching.Select(monster =>
			{
				var proximity = Math.Max(1, 5 - Math.Abs(monster.Level - options.PartyLevel));
				var repeats = selected.Any(group => string.Equals(group.Monster.Id, monster.Id, StringComparison.Ordinal)) ? 1 : 2;
				return Math.Max(1, proximity * repeats);
			}).ToArray();
			var totalWeight = weights.Sum();
			var roll = rng.Next(1, totalWeight + 1);
			var chosenIndex = 0;
			var accumulated = 0;
			for (var i = 0; i < weights.Length; i++)
			{
				accumulated += weights[i];
				if (roll <= accumulated)
				{
					chosenIndex = i;
					break;
				}
			}

			var chosen = matching[chosenIndex];
			var maxGroupCount = GetMaxGroupCount(chosen);
			var affordable = remainingBudget / chosen.Experience;
			var capacity = options.MaxEnemyCount - enemyCount;
			var count = Math.Min(maxGroupCount, Math.Min(affordable, capacity));
			if (count < 1)
				return false;

			remainingBudget -= count * chosen.Experience;
			enemyCount += count;
			var existingIndex = selected.FindIndex(group => string.Equals(group.Monster.Id, chosen.Id, StringComparison.Ordinal));
			if (existingIndex >= 0)
				selected[existingIndex] = new SelectedGroup(chosen, selected[existingIndex].Count + count);
			else
				selected.Add(new SelectedGroup(chosen, count));
			return true;
		}

		foreach (var slot in slots)
			TryAddGroup(slot, compositionCandidates);

		var allowedCompositionRoles = slots.SelectMany(slot => slot).Distinct().ToArray();
		while (enemyCount < options.MaxEnemyCount && remainingBudget >= candidates.Min(monster => monster.Experience))
		{
			if (!TryAddGroup(allowedCompositionRoles, compositionCandidates))
				break;
		}

		if (selected.Count == 0)
		{
			if (!TryAddGroup(null, compositionCandidates, fallbackToAny: true))
				throw new InvalidOperationException("No monsters fit the encounter budget and filters.");
		}

		var chosenMonsters = selected.SelectMany(group => Enumerable.Repeat(group.Monster, group.Count)).ToList();
		var rewardItems = chosenMonsters
			.SelectMany(monster => monster.LootItems)
			.GroupBy(item => item.Id)
			.Select(group => group.First())
			.ToArray();
		var enemies = selected
			.Select(group => new EncounterEnemy
			{
				Name = group.Monster.Name,
				MonsterId = group.Monster.Id,
				Count = group.Count,
				Monster = group.Monster
			})
			.ToArray();
		var environmentLabel = environment ?? "the wilds";
		var compositionLabel = options.Composition.ToString();
		var dangerLabel = options.Danger.ToString().ToLowerInvariant();
		var encounter = new EncounterDefinition
		{
			Id = string.IsNullOrWhiteSpace(options.Id)
				? $"built-{options.Composition.ToString().ToLowerInvariant()}-{dangerLabel}"
				: options.Id,
			Name = string.IsNullOrWhiteSpace(options.Name)
				? $"{compositionLabel} ({options.Danger})"
				: options.Name,
			Description = string.IsNullOrWhiteSpace(options.Description)
				? $"A {dangerLabel} {compositionLabel.ToLowerInvariant()} encounter built for {options.PartySize} level-{options.PartyLevel} adventurers in {environmentLabel}."
				: options.Description,
			Danger = options.Danger,
			LoreSkill = options.LoreSkill ?? InferLoreSkill(chosenMonsters),
			Gold = chosenMonsters.Sum(monster => monster.Gold),
			RewardItemIds = rewardItems.Select(item => item.Id).ToArray(),
			RewardItems = rewardItems,
			Enemies = enemies
		};
		encounter.EnsureValid();
		return encounter;
	}

	private static bool IsUniqueBoss(MonsterDefinition monster)
	{
		return monster.Traits.Contains("unique", StringComparer.OrdinalIgnoreCase)
			|| string.Equals(monster.Id, "morvane", StringComparison.Ordinal);
	}

	private static bool IsPackMonster(MonsterDefinition monster)
	{
		return monster.Type is MonsterType.Animal or MonsterType.Vermin or MonsterType.MagicalBeast or MonsterType.Dragon;
	}

	private static int GetMaxGroupCount(MonsterDefinition monster)
	{
		if (monster.Traits.Contains("swarm", StringComparer.OrdinalIgnoreCase))
			return 1;
		return monster.Role switch
		{
			MonsterRole.Minion => 3,
			MonsterRole.Skirmisher => 2,
			_ => 1
		};
	}

	private static Skill InferLoreSkill(IReadOnlyList<MonsterDefinition> monsters)
	{
		if (monsters.Count == 0)
			return Skill.Society;
		var dominantType = monsters
			.GroupBy(monster => monster.Type)
			.OrderByDescending(group => group.Count())
			.ThenBy(group => group.Key)
			.First()
			.Key;
		return dominantType switch
		{
			MonsterType.Animal or MonsterType.Vermin or MonsterType.Plant or MonsterType.Fey => Skill.Nature,
			MonsterType.Undead => Skill.Religion,
			MonsterType.Humanoid or MonsterType.Giant or MonsterType.MonstrousHumanoid => Skill.Society,
			_ => Skill.Arcana
		};
	}

	private sealed record SelectedGroup(MonsterDefinition Monster, int Count);
}
