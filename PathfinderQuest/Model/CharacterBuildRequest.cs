using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed record CharacterBuildRequest
{
	public string Name { get; init; } = string.Empty;
	public string AncestryId { get; init; } = string.Empty;
	public string HeritageId { get; init; } = string.Empty;
	public string BackgroundId { get; init; } = string.Empty;
	public string ClassId { get; init; } = string.Empty;
	public Ability KeyAbility { get; init; }
	[JsonConverter(typeof(AbilityBoostsJsonConverter))]
	public Dictionary<Ability, int> AbilityBoosts { get; init; } = new();
	public Skill[] TrainedSkills { get; init; } = Array.Empty<Skill>();
}
