namespace PathfinderQuest.Model;

public sealed class HeritageDefinition
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string AncestryId { get; init; }
	public required string Description { get; init; }
}
