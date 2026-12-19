namespace PathfinderQuest.Model;

public sealed class CombatAttack
{
	public string Name { get; init; } = "Strike";
	public int AttackBonus { get; init; }
	public string DamageDice { get; init; } = "1d4";
	public int DamageBonus { get; init; }
	public string DamageType { get; init; } = "bludgeoning";
	public int ReachTiles { get; init; } = 1;
}

public sealed class Combatant
{
	private readonly Dictionary<CombatCondition, int> _conditions = new();
	private int? _currentHitPoints;

	public required string Id { get; init; }
	public required string Name { get; init; }
	public required CombatTeam Team { get; init; }
	public required int MaxHitPoints { get; init; }
	public required int ArmorClass { get; init; }
	public required int Fortitude { get; init; }
	public required int Reflex { get; init; }
	public required int Will { get; init; }
	public required int InitiativeModifier { get; init; }
	public int SpeedFeet { get; init; } = 25;
	public int MeleeAttackBonus { get; init; }
	public int RangedAttackBonus { get; init; }
	public int SpellAttackBonus { get; init; }
	public int SpellSaveDC { get; init; } = 10;
	public IReadOnlyList<CombatAttack> Attacks { get; init; } = Array.Empty<CombatAttack>();
	public IReadOnlyList<CombatAbilityDefinition> Abilities { get; init; } = Array.Empty<CombatAbilityDefinition>();
	public IReadOnlyList<MonsterDamageAdjustment> Resistances { get; init; } = Array.Empty<MonsterDamageAdjustment>();
	public IReadOnlyList<MonsterDamageAdjustment> Weaknesses { get; init; } = Array.Empty<MonsterDamageAdjustment>();
	public string SpriteId { get; init; } = string.Empty;
	public EnemyAiProfileDefinition AiProfile { get; init; }
	public int X { get; set; }
	public int Y { get; set; }
	public int Initiative { get; internal set; }

	public int CurrentHitPoints
	{
		get => _currentHitPoints ?? MaxHitPoints;
		set => _currentHitPoints = Math.Clamp(value, 0, MaxHitPoints);
	}

	public bool IsAlive => CurrentHitPoints > 0;
	public int StrideTiles => Math.Max(1, SpeedFeet / 5);
	public IReadOnlyDictionary<CombatCondition, int> Conditions => _conditions;

	public int TakeDamage(int amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount));

		var before = CurrentHitPoints;
		CurrentHitPoints = Math.Max(0, before - amount);
		return before - CurrentHitPoints;
	}

	public int Heal(int amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount));

		var before = CurrentHitPoints;
		CurrentHitPoints = Math.Min(MaxHitPoints, before + amount);
		return CurrentHitPoints - before;
	}

	public void SetCondition(CombatCondition condition, int value)
	{
		if (!Enum.IsDefined(typeof(CombatCondition), condition))
			throw new ArgumentOutOfRangeException(nameof(condition));
		if (value < 0)
			throw new ArgumentOutOfRangeException(nameof(value));

		if (value == 0)
			_conditions.Remove(condition);
		else
			_conditions[condition] = value;
	}

	public void RemoveCondition(CombatCondition condition)
	{
		if (!Enum.IsDefined(typeof(CombatCondition), condition))
			throw new ArgumentOutOfRangeException(nameof(condition));

		_conditions.Remove(condition);
	}

	public int GetConditionValue(CombatCondition condition)
	{
		if (!Enum.IsDefined(typeof(CombatCondition), condition))
			throw new ArgumentOutOfRangeException(nameof(condition));

		return _conditions.TryGetValue(condition, out var value) ? value : 0;
	}

	public bool HasCondition(CombatCondition condition)
	{
		return GetConditionValue(condition) > 0;
	}

	public static Combatant FromCharacter(PathfinderCharacter character, CombatTeam team, int x, int y)
	{
		ArgumentNullException.ThrowIfNull(character);

		var strengthModifier = character.AbilityScores.GetModifier(Ability.Strength);
		var dexterityModifier = character.AbilityScores.GetModifier(Ability.Dexterity);
		var keyAbilityModifier = character.AbilityScores.GetModifier(character.KeyAbility);
		var trainedBonus = Proficiency.GetBonus(ProficiencyRank.Trained, character.Level);
		var spellAttackBonus = keyAbilityModifier + trainedBonus;

		return new Combatant
		{
			Id = $"character:{character.Name}",
			Name = character.Name,
			Team = team,
			MaxHitPoints = character.MaxHitPoints,
			ArmorClass = character.ArmorClass,
			Fortitude = character.Fortitude,
			Reflex = character.Reflex,
			Will = character.Will,
			InitiativeModifier = character.Perception,
			SpeedFeet = character.Ancestry.Speed,
			MeleeAttackBonus = strengthModifier + trainedBonus,
			RangedAttackBonus = dexterityModifier + trainedBonus,
			SpellAttackBonus = spellAttackBonus,
			SpellSaveDC = 10 + spellAttackBonus,
			Attacks = new[] { BuildCharacterAttack(character) },
			Abilities = character.Abilities,
			X = x,
			Y = y
		};
	}

	private static CombatAttack BuildCharacterAttack(PathfinderCharacter character)
	{
		var strengthModifier = character.AbilityScores.GetModifier(Ability.Strength);
		var attackBonus = strengthModifier + Proficiency.GetBonus(ProficiencyRank.Trained, character.Level);
		if (character.Equipment.TryGetValue(EquipmentSlot.Weapon, out var weapon)
			&& !string.IsNullOrWhiteSpace(weapon.Damage))
		{
			var parts = weapon.Damage.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			return new CombatAttack
			{
				Name = weapon.Name,
				AttackBonus = attackBonus,
				DamageDice = parts.Length > 0 ? parts[0] : "1d4",
				DamageBonus = strengthModifier,
				DamageType = parts.Length > 1 ? parts[1] : "bludgeoning"
			};
		}

		return new CombatAttack
		{
			Name = "Fist",
			AttackBonus = attackBonus,
			DamageDice = "1d4",
			DamageBonus = strengthModifier,
			DamageType = "bludgeoning"
		};
	}
}
