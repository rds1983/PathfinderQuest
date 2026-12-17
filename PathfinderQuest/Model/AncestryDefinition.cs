namespace PathfinderQuest.Model;

public sealed class AncestryDefinition
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string Description { get; init; }
	public required int HitPoints { get; init; }
	public required CharacterSize Size { get; init; }
	public required int Speed { get; init; }
	public required Ability[] AbilityBoosts { get; init; }
	public required int FreeAbilityBoosts { get; init; }
	public required Ability[] AbilityFlaws { get; init; }
	public required string[] Traits { get; init; }
}
