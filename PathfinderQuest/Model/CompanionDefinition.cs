namespace PathfinderQuest.Model;

public sealed class CompanionDefinition
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string Title { get; init; }
	public required string Description { get; init; }
	public required string RecruitDialogue { get; init; }
	public required CharacterBuildRequest Build { get; init; }
}
