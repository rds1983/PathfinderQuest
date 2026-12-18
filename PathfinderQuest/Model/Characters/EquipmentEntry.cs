namespace PathfinderQuest.Model;

public sealed class EquipmentEntry
{
	public const string HeroOwnerId = "hero";

	public string OwnerId { get; }
	public EquipmentSlot Slot { get; }
	public ItemDefinition Item { get; }

	public EquipmentEntry(string ownerId, EquipmentSlot slot, ItemDefinition item)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
		if (slot == EquipmentSlot.None || !Enum.IsDefined(typeof(EquipmentSlot), slot))
			throw new ArgumentOutOfRangeException(nameof(slot));
		ArgumentNullException.ThrowIfNull(item);

		OwnerId = ownerId;
		Slot = slot;
		Item = item;
	}
}
