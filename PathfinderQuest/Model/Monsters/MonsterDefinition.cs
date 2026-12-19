using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public enum MonsterType
{
	Aberration,
	Animal,
	Construct,
	Dragon,
	Elemental,
	Fey,
	Fiend,
	Giant,
	Humanoid,
	MagicalBeast,
	MonstrousHumanoid,
	Ooze,
	Outsider,
	Plant,
	Undead,
	Vermin
}

public enum MonsterRole
{
	Minion,
	Skirmisher,
	Brute,
	Caster,
	Controller,
	Guardian,
	Boss
}

public sealed class MonsterDamageAdjustment
{
	public string DamageType { get; init; } = string.Empty;
	public int Value { get; init; }
}

public sealed class MonsterAttackDefinition
{
	public string Name { get; init; } = "Strike";
	public int AttackBonus { get; init; }
	public string DamageDice { get; init; } = "1d4";
	public int DamageBonus { get; init; }
	public string DamageType { get; init; } = "bludgeoning";
	public int ReachTiles { get; init; } = 1;
}

public sealed class MonsterDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public string Family { get; init; } = string.Empty;
	public MonsterType Type { get; init; } = MonsterType.Animal;
	public MonsterRole Role { get; init; } = MonsterRole.Skirmisher;
	public int Level { get; init; } = 1;
	public int MaxHitPoints { get; init; } = 1;
	public int ArmorClass { get; init; } = 10;
	public int Fortitude { get; init; }
	public int Reflex { get; init; }
	public int Will { get; init; }
	public int InitiativeModifier { get; init; }
	public int SpeedFeet { get; init; } = 25;
	public int MeleeAttackBonus { get; init; }
	public int RangedAttackBonus { get; init; }
	public int SpellAttackBonus { get; init; }
	public int SpellSaveDC { get; init; } = 10;
	public string[] Traits { get; init; } = Array.Empty<string>();
	public MonsterAttackDefinition[] Attacks { get; init; } = Array.Empty<MonsterAttackDefinition>();
	public string[] AbilityIds { get; init; } = Array.Empty<string>();
	public MonsterDamageAdjustment[] Resistances { get; init; } = Array.Empty<MonsterDamageAdjustment>();
	public MonsterDamageAdjustment[] Weaknesses { get; init; } = Array.Empty<MonsterDamageAdjustment>();
	public int Gold { get; init; }
	public int Experience { get; init; }
	public string[] LootItemIds { get; init; } = Array.Empty<string>();
	public string AiProfileId { get; init; } = string.Empty;
	public string SpriteId { get; init; } = string.Empty;
	public string Environment { get; init; } = string.Empty;

	[JsonIgnore]
	public CombatAbilityDefinition[] Abilities { get; internal set; } = Array.Empty<CombatAbilityDefinition>();

	[JsonIgnore]
	public EnemyAiProfileDefinition AiProfile { get; internal set; }

	[JsonIgnore]
	public ItemDefinition[] LootItems { get; internal set; } = Array.Empty<ItemDefinition>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Description))
			errors.Add("description must be non-empty.");
		if (string.IsNullOrWhiteSpace(Family))
			errors.Add("family must be non-empty.");
		if (!Enum.IsDefined(typeof(MonsterType), Type))
			errors.Add("type must be a valid monster type.");
		if (!Enum.IsDefined(typeof(MonsterRole), Role))
			errors.Add("role must be a valid monster role.");
		if (Level < 0 || Level > 25)
			errors.Add("level must be between 0 and 25.");
		if (MaxHitPoints < 1)
			errors.Add("maxHitPoints must be positive.");
		if (ArmorClass < 1)
			errors.Add("armorClass must be positive.");
		if (Fortitude < 0 || Reflex < 0 || Will < 0)
			errors.Add("saves cannot be negative.");
		if (SpeedFeet < 5)
			errors.Add("speedFeet must be at least 5.");
		if (MeleeAttackBonus < 0 || RangedAttackBonus < 0 || SpellAttackBonus < 0)
			errors.Add("attack bonuses cannot be negative.");
		if (SpellSaveDC < 1)
			errors.Add("spellSaveDc must be positive.");
		if (Gold < 0)
			errors.Add("gold cannot be negative.");
		if (Experience < 1)
			errors.Add("experience must be positive.");
		ValidateStringArray(Traits, "traits", errors, null);
		ValidateStringArray(AbilityIds, "abilityIds", errors, null);
		ValidateStringArray(LootItemIds, "lootItemIds", errors, null);
		ValidateDamageAdjustments(Resistances, "resistances", errors);
		ValidateDamageAdjustments(Weaknesses, "weaknesses", errors);

		if (Attacks is null || Attacks.Length == 0)
		{
			errors.Add("attacks must contain at least one attack.");
		}
		else
		{
			foreach (var attack in Attacks)
			{
				if (attack is null)
				{
					errors.Add("attacks cannot contain null entries.");
					continue;
				}
				if (string.IsNullOrWhiteSpace(attack.Name))
					errors.Add("attacks contain an empty name.");
				if (attack.AttackBonus < 0)
					errors.Add($"attack '{attack.Name}' has a negative attackBonus.");
				if (!IsValidDiceExpression(attack.DamageDice))
					errors.Add($"attack '{attack.Name}' damageDice '{attack.DamageDice}' must use NdM format.");
				if (attack.DamageBonus < 0)
					errors.Add($"attack '{attack.Name}' has a negative damageBonus.");
				if (string.IsNullOrWhiteSpace(attack.DamageType))
					errors.Add($"attack '{attack.Name}' damageType must be non-empty.");
				if (attack.ReachTiles < 1)
					errors.Add($"attack '{attack.Name}' reachTiles must be positive.");
			}
		}

		if (string.IsNullOrWhiteSpace(AiProfileId))
			errors.Add("aiProfileId must be non-empty.");
		if (string.IsNullOrWhiteSpace(SpriteId))
			errors.Add("spriteId must be non-empty.");
		if (string.IsNullOrWhiteSpace(Environment))
			errors.Add("environment must be non-empty.");

		if (errors.Count > 0)
			throw new InvalidDataException($"Monster '{Id}' is invalid: {string.Join(" ", errors)}");
	}

	private static void ValidateStringArray(string[] values, string field, List<string> errors, HashSet<string> seen)
	{
		if (values is null)
		{
			errors.Add($"{field} cannot be null.");
			return;
		}

		foreach (var value in values)
		{
			if (string.IsNullOrWhiteSpace(value))
				errors.Add($"{field} cannot contain an empty value.");
			else if (seen is not null && !seen.Add(value))
				errors.Add($"{field} contains duplicate value '{value}'.");
		}
	}

	private static void ValidateDamageAdjustments(MonsterDamageAdjustment[] adjustments, string field, List<string> errors)
	{
		if (adjustments is null)
		{
			errors.Add($"{field} cannot be null.");
			return;
		}

		var seenTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var adjustment in adjustments)
		{
			if (adjustment is null)
			{
				errors.Add($"{field} cannot contain null entries.");
				continue;
			}
			if (string.IsNullOrWhiteSpace(adjustment.DamageType))
				errors.Add($"{field} cannot contain an empty damageType.");
			else if (!seenTypes.Add(adjustment.DamageType))
				errors.Add($"{field} contains duplicate damageType '{adjustment.DamageType}'.");
			if (adjustment.Value < 1)
				errors.Add($"{field} entry '{adjustment.DamageType}' requires a positive value.");
		}
	}

	private static bool IsValidDiceExpression(string expression)
	{
		if (string.IsNullOrWhiteSpace(expression))
			return false;
		var parts = expression.Split('d', StringSplitOptions.RemoveEmptyEntries);
		return parts.Length == 2
			&& int.TryParse(parts[0], out var count)
			&& int.TryParse(parts[1], out var sides)
			&& count >= 1
			&& sides >= 1;
	}
}
