using PathfinderQuest.Model;

namespace PathfinderQuest.Data;

public sealed record SaveSlotData
{
	public required PathfinderCharacter Character { get; init; }
	public string[] Companions { get; init; } = Array.Empty<string>();
}
