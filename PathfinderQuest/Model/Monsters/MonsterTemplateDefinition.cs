using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class MonsterTemplateDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public string NameFormat { get; init; } = string.Empty;
	public int LevelDelta { get; init; }
	public double HitPointMultiplier { get; init; } = 1;
	public int ArmorClassDelta { get; init; }
	public int AttackBonusDelta { get; init; }
	public int DamageBonusDelta { get; init; }
	public double ExperienceMultiplier { get; init; } = 1;
	public double GoldMultiplier { get; init; } = 1;
	public string[] TraitsAdd { get; init; } = Array.Empty<string>();
	public string[] AbilityIdsAdd { get; init; } = Array.Empty<string>();
	public MonsterDamageAdjustment[] ResistancesAdd { get; init; } = Array.Empty<MonsterDamageAdjustment>();
	public MonsterDamageAdjustment[] WeaknessesAdd { get; init; } = Array.Empty<MonsterDamageAdjustment>();
	public MonsterRole? RoleOverride { get; init; }
	public MonsterType? TypeOverride { get; init; }
	public string AiProfileOverride { get; init; } = string.Empty;

	[JsonIgnore]
	public CombatAbilityDefinition[] AbilitiesAdded { get; internal set; } = Array.Empty<CombatAbilityDefinition>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Description))
			errors.Add("description must be non-empty.");
		if (string.IsNullOrWhiteSpace(NameFormat))
			errors.Add("nameFormat must be non-empty.");
		else if (!NameFormat.Contains("{name}", StringComparison.Ordinal))
			errors.Add("nameFormat must contain '{name}'.");
		if (LevelDelta < -5 || LevelDelta > 5)
			errors.Add("levelDelta must be between -5 and 5.");
		if (HitPointMultiplier <= 0)
			errors.Add("hitPointMultiplier must be positive.");
		if (ArmorClassDelta < -10 || ArmorClassDelta > 10)
			errors.Add("armorClassDelta must be between -10 and 10.");
		if (AttackBonusDelta < -10 || AttackBonusDelta > 10)
			errors.Add("attackBonusDelta must be between -10 and 10.");
		if (DamageBonusDelta < -10 || DamageBonusDelta > 10)
			errors.Add("damageBonusDelta must be between -10 and 10.");
		if (ExperienceMultiplier <= 0)
			errors.Add("experienceMultiplier must be positive.");
		if (GoldMultiplier < 0)
			errors.Add("goldMultiplier cannot be negative.");
		if (RoleOverride.HasValue && !Enum.IsDefined(typeof(MonsterRole), RoleOverride.Value))
			errors.Add("roleOverride must be a valid monster role.");
		if (TypeOverride.HasValue && !Enum.IsDefined(typeof(MonsterType), TypeOverride.Value))
			errors.Add("typeOverride must be a valid monster type.");
		if (AiProfileOverride is not null && AiProfileOverride.Any(char.IsWhiteSpace))
			errors.Add("aiProfileOverride has invalid whitespace.");
		ValidateStringArray(TraitsAdd, "traitsAdd", errors);
		ValidateStringArray(AbilityIdsAdd, "abilityIdsAdd", errors);
		ValidateDamageAdjustments(ResistancesAdd, "resistancesAdd", errors);
		ValidateDamageAdjustments(WeaknessesAdd, "weaknessesAdd", errors);

		if (errors.Count > 0)
			throw new InvalidDataException($"Monster template '{Id}' is invalid: {string.Join(" ", errors)}");
	}

	private static void ValidateStringArray(string[] values, string field, List<string> errors)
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
}

public sealed class MonsterVariantDefinition
{
	public string Id { get; init; } = string.Empty;
	public string BaseMonsterId { get; init; } = string.Empty;
	public string TemplateId { get; init; } = string.Empty;
	public string SpriteId { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public string Environment { get; init; } = string.Empty;

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(BaseMonsterId))
			errors.Add("baseMonsterId must be non-empty.");
		if (string.IsNullOrWhiteSpace(TemplateId))
			errors.Add("templateId must be non-empty.");
		if (string.IsNullOrWhiteSpace(SpriteId))
			errors.Add("spriteId must be non-empty.");
		if (errors.Count > 0)
			throw new InvalidDataException($"Monster variant '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}
