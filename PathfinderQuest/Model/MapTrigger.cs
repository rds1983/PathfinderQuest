namespace PathfinderQuest.Model;

public sealed class MapTrigger
{
	public required string Id { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }
	public required string Message { get; init; }
}
