using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class CompanionDefinition
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string Title { get; init; }
	public required string Description { get; init; }
	public required string RecruitDialogue { get; init; }
	public required string AncestryId { get; init; }
	public required string HeritageId { get; init; }
	public required string BackgroundId { get; init; }
	public required string ClassId { get; init; }
	public required Ability KeyAbility { get; init; }

	[JsonConverter(typeof(AbilityBoostsJsonConverter))]
	public Dictionary<Ability, int> AbilityBoosts { get; init; } = new();

	public Skill[] TrainedSkills { get; init; } = Array.Empty<Skill>();

	[JsonIgnore]
	public PathfinderCharacter Character { get; set; }
}
