using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class SavesDefinition
{
	public required ProficiencyRank Fortitude { get; init; }
	public required ProficiencyRank Reflex { get; init; }
	public required ProficiencyRank Will { get; init; }
}

public sealed class ClassDefinition
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string Description { get; init; }
	public required int HitPointsPerLevel { get; init; }
	public required Ability[] KeyAbilities { get; init; }
	public required SavesDefinition Saves { get; init; }
	public required ProficiencyRank DefenseRank { get; init; }
	public required ProficiencyRank PerceptionRank { get; init; }
	public required int TrainedSkillCount { get; init; }
	public required Skill[] ClassSkills { get; init; }
	public string[] AbilityIds { get; init; } = Array.Empty<string>();

	[JsonIgnore]
	public CombatAbilityDefinition[] Abilities { get; internal set; } = Array.Empty<CombatAbilityDefinition>();
}
