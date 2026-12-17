namespace PathfinderQuest.Model;

public sealed class BackgroundDefinition
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string Description { get; init; }
	public required Ability[] AbilityBoosts { get; init; }
	public required Skill TrainedSkill { get; init; }
	public required string SkillFeatId { get; init; }
}
