namespace PathfinderQuest.Model;

public sealed record CharacterBuildRequest
{
	public string Name { get; init; } = string.Empty;
	public string AncestryId { get; init; } = string.Empty;
	public string HeritageId { get; init; } = string.Empty;
	public string BackgroundId { get; init; } = string.Empty;
	public string ClassId { get; init; } = string.Empty;
	public Ability KeyAbility { get; init; }
	public Ability[] FreeAncestryBoosts { get; init; } = Array.Empty<Ability>();
	public Ability[] FreeAbilityBoosts { get; init; } = Array.Empty<Ability>();
	public Skill[] TrainedSkills { get; init; } = Array.Empty<Skill>();
}
