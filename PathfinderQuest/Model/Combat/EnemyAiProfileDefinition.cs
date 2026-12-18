namespace PathfinderQuest.Model;

public enum EnemyAiTargeting
{
	Nearest,
	LowestHitPoints,
	LowestArmorClass
}

public sealed class EnemyAiAbilityWeight
{
	public string AbilityId { get; init; } = string.Empty;
	public int Weight { get; init; }
}

public sealed class EnemyAiProfileDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public EnemyAiTargeting Targeting { get; init; } = EnemyAiTargeting.Nearest;
	public int PreferredRangeTiles { get; init; } = 1;
	public int RetreatBelowHitPointPercent { get; init; }
	public int BasicAttackWeight { get; init; } = 10;
	public EnemyAiAbilityWeight[] AbilityWeights { get; init; } = Array.Empty<EnemyAiAbilityWeight>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Description))
			errors.Add("description must be non-empty.");
		if (!Enum.IsDefined(typeof(EnemyAiTargeting), Targeting))
			errors.Add("targeting must be a valid targeting mode.");
		if (PreferredRangeTiles < 0)
			errors.Add("preferredRangeTiles cannot be negative.");
		if (RetreatBelowHitPointPercent < 0 || RetreatBelowHitPointPercent > 100)
			errors.Add("retreatBelowHitPointPercent must be between 0 and 100.");
		if (BasicAttackWeight < 0)
			errors.Add("basicAttackWeight cannot be negative.");
		if (AbilityWeights is null)
		{
			errors.Add("abilityWeights cannot be null.");
		}
		else
		{
			var seenIds = new HashSet<string>(StringComparer.Ordinal);
			foreach (var entry in AbilityWeights)
			{
				if (entry is null)
				{
					errors.Add("abilityWeights cannot contain null entries.");
					continue;
				}
				if (string.IsNullOrWhiteSpace(entry.AbilityId))
					errors.Add("abilityWeights entries require a non-empty abilityId.");
				else if (!seenIds.Add(entry.AbilityId))
					errors.Add($"abilityWeights contains duplicate abilityId '{entry.AbilityId}'.");
				if (entry.Weight <= 0)
					errors.Add($"abilityWeights entry '{entry.AbilityId}' requires a positive weight.");
			}
		}

		if (BasicAttackWeight == 0 && (AbilityWeights is null || AbilityWeights.Length == 0))
			errors.Add("at least one action source is required (basicAttackWeight or abilityWeights).");

		if (errors.Count > 0)
			throw new InvalidDataException($"Enemy AI profile '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}
