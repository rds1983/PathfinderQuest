namespace PathfinderQuest.Model;

public enum CombatAbilityKind
{
	Ability,
	Spell,
	Consumable
}

public enum CombatAbilityTarget
{
	Enemy,
	Ally,
	Self
}

public enum CombatAbilityResolution
{
	Attack,
	Save,
	Automatic
}

public enum CombatAttackKind
{
	Melee,
	Ranged,
	Spell
}

public sealed class CombatConditionEffect
{
	public CombatCondition Condition { get; init; }
	public int Value { get; init; } = 1;
}

public sealed class CombatAbilityDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public CombatAbilityKind Kind { get; init; } = CombatAbilityKind.Ability;
	public int ActionCost { get; init; } = 1;
	public CombatAbilityTarget Target { get; init; } = CombatAbilityTarget.Enemy;
	public CombatAbilityResolution Resolution { get; init; } = CombatAbilityResolution.Attack;
	public CombatAttackKind AttackKind { get; init; } = CombatAttackKind.Melee;
	public CombatSave? Save { get; init; }
	public int RangeTiles { get; init; } = 1;
	public string DamageDice { get; init; } = string.Empty;
	public int DamageBonus { get; init; }
	public string DamageType { get; init; } = "untyped";
	public string HealDice { get; init; } = string.Empty;
	public int HealBonus { get; init; }
	public CombatConditionEffect[] Conditions { get; init; } = Array.Empty<CombatConditionEffect>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Description))
			errors.Add("description must be non-empty.");
		if (!Enum.IsDefined(typeof(CombatAbilityKind), Kind))
			errors.Add("kind must be a valid ability kind.");
		if (!Enum.IsDefined(typeof(CombatAbilityTarget), Target))
			errors.Add("target must be a valid target type.");
		if (!Enum.IsDefined(typeof(CombatAbilityResolution), Resolution))
			errors.Add("resolution must be a valid resolution type.");
		if (!Enum.IsDefined(typeof(CombatAttackKind), AttackKind))
			errors.Add("attackKind must be a valid attack kind.");
		if (ActionCost < 1 || ActionCost > 3)
			errors.Add("actionCost must be between 1 and 3.");
		if (RangeTiles < 0)
			errors.Add("rangeTiles cannot be negative.");
		if (Resolution == CombatAbilityResolution.Save && Save is null)
			errors.Add("save resolution requires a save type.");
		if (Save is not null && !Enum.IsDefined(typeof(CombatSave), Save.Value))
			errors.Add("save must be a valid save type.");
		if (DamageBonus < 0)
			errors.Add("damageBonus cannot be negative.");
		if (HealBonus < 0)
			errors.Add("healBonus cannot be negative.");
		if (!string.IsNullOrWhiteSpace(DamageDice) && !IsValidDiceExpression(DamageDice))
			errors.Add($"damageDice '{DamageDice}' must use NdM format.");
		if (!string.IsNullOrWhiteSpace(HealDice) && !IsValidDiceExpression(HealDice))
			errors.Add($"healDice '{HealDice}' must use NdM format.");
		if (!string.IsNullOrWhiteSpace(DamageDice) && !string.IsNullOrWhiteSpace(HealDice))
			errors.Add("an ability cannot have both damageDice and healDice.");
		if (string.IsNullOrWhiteSpace(DamageDice) && DamageBonus > 0)
			errors.Add("damageBonus requires damageDice.");
		if (string.IsNullOrWhiteSpace(HealDice) && HealBonus > 0)
			errors.Add("healBonus requires healDice.");
		if (string.IsNullOrWhiteSpace(DamageDice) && string.IsNullOrWhiteSpace(HealDice) && (Conditions is null || Conditions.Length == 0))
			errors.Add("an ability must deal damage, heal, or apply a condition.");
		if (Conditions is null)
			errors.Add("conditions cannot be null.");
		else
		{
			foreach (var effect in Conditions)
			{
				if (effect is null)
				{
					errors.Add("conditions cannot contain null entries.");
					continue;
				}
				if (!Enum.IsDefined(typeof(CombatCondition), effect.Condition))
					errors.Add("conditions contain an invalid condition.");
				if (effect.Value < 1)
					errors.Add($"condition '{effect.Condition}' has a non-positive value.");
			}
		}

		if (errors.Count > 0)
			throw new InvalidDataException($"Combat ability '{Id}' is invalid: {string.Join(" ", errors)}");
	}

	private static bool IsValidDiceExpression(string expression)
	{
		var parts = expression.Split('d', StringSplitOptions.RemoveEmptyEntries);
		return parts.Length == 2
			&& int.TryParse(parts[0], out var count)
			&& int.TryParse(parts[1], out var sides)
			&& count >= 1
			&& sides >= 1;
	}
}
