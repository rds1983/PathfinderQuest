namespace PathfinderQuest.Model;

public sealed class ItemEntry
{
	public ItemDefinition Item { get; }
	public int Count { get; set; }

	public ItemEntry(ItemDefinition item, int count = 1)
	{
		ArgumentNullException.ThrowIfNull(item);
		if (count <= 0)
			throw new ArgumentOutOfRangeException(nameof(count));

		Item = item;
		Count = count;
	}
}
