using PathfinderQuest.Model;

namespace PathfinderQuest.Data;

public sealed record CompanionProgressEntry(
	string OwnerId,
	int Level,
	int ExperiencePoints,
	int PendingFeatChoices,
	int PendingAbilityChoices,
	FeatDefinition[] Feats,
	CombatAbilityDefinition[] Abilities);

public sealed record SaveData
{
	public const string HeroOwnerId = EquipmentEntry.HeroOwnerId;

	public required PathfinderCharacter Character { get; init; }
	public DateTime SavedAt { get; init; }
	public string[] Companions { get; init; } = Array.Empty<string>();
	public int Gold { get; init; }
	public ItemEntry[] Items { get; init; } = Array.Empty<ItemEntry>();
	public string MapId { get; init; } = "first-town";
	public int TileX { get; init; } = 9;
	public int TileY { get; init; } = 5;
	public FacingDirection Facing { get; init; } = FacingDirection.Down;
	public string[] OpenedLootPoints { get; init; } = Array.Empty<string>();
	public string[] StoryFlags { get; init; } = Array.Empty<string>();
	public string[] PlayedScenes { get; init; } = Array.Empty<string>();
	public string[] TriggeredTriggers { get; init; } = Array.Empty<string>();
	public EquipmentEntry[] Equipment { get; init; } = Array.Empty<EquipmentEntry>();
	public QuestEntry[] Quests { get; init; } = Array.Empty<QuestEntry>();
	public CompanionProgressEntry[] CompanionProgress { get; init; } = Array.Empty<CompanionProgressEntry>();
}
