namespace PathfinderQuest.World;

public sealed class MapExit
{
	public required string Id { get; init; }
	public required string Label { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }
	public required string TargetMapId { get; init; }
	public required int TargetTileX { get; init; }
	public required int TargetTileY { get; init; }
}
