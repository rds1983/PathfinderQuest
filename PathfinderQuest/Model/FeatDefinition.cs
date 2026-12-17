namespace PathfinderQuest.Model;

public sealed class FeatDefinition
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string Description { get; init; }
	public required FeatCategory Category { get; init; }
}
