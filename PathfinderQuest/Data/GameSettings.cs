namespace PathfinderQuest.Data;

public sealed record GameSettings
{
	public required string Title { get; init; }
	public required int MaxPartySize { get; init; }
	public int StartingGold { get; init; } = 100;
}
