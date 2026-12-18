namespace PathfinderQuest.Model;

public sealed class Inventory
{
	private readonly List<ItemEntry> _items = new();

	public int Gold { get; private set; }
	public IReadOnlyList<ItemEntry> Items => _items;

	public Inventory(int startingGold)
	{
		if (startingGold < 0)
			throw new ArgumentOutOfRangeException(nameof(startingGold));
		Gold = startingGold;
	}

	public int GetCount(ItemDefinition item)
	{
		ArgumentNullException.ThrowIfNull(item);
		var entry = FindEntry(_items, item);
		return entry is null ? 0 : entry.Count;
	}

	public void AddGold(int amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount));
		Gold += amount;
	}

	public bool TrySpendGold(int amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount));
		if (Gold < amount)
			return false;

		Gold -= amount;
		return true;
	}

	public void AddItem(ItemDefinition item, int count = 1)
	{
		ArgumentNullException.ThrowIfNull(item);
		if (count <= 0)
			throw new ArgumentOutOfRangeException(nameof(count));

		AddToEntries(_items, item, count);
	}

	public bool RemoveItem(ItemDefinition item, int count = 1)
	{
		ArgumentNullException.ThrowIfNull(item);
		if (count <= 0)
			throw new ArgumentOutOfRangeException(nameof(count));

		var entry = FindEntry(_items, item);
		if (entry is null || entry.Count < count)
			return false;

		if (entry.Count == count)
			_items.Remove(entry);
		else
			entry.Count -= count;
		return true;
	}

	public bool TryBuy(ItemDefinition item)
	{
		ArgumentNullException.ThrowIfNull(item);
		if (Gold < item.Price)
			return false;

		Gold -= item.Price;
		AddItem(item);
		return true;
	}

	public bool TryEquip(PathfinderCharacter character, ItemDefinition item)
	{
		ArgumentNullException.ThrowIfNull(character);
		ArgumentNullException.ThrowIfNull(item);

		if (item.Slot == EquipmentSlot.None || GetCount(item) <= 0)
			return false;

		RemoveItem(item);
		var replaced = character.Equip(item);
		if (replaced is not null)
			AddItem(replaced);
		return true;
	}

	public bool TryUnequip(PathfinderCharacter character, EquipmentSlot slot)
	{
		ArgumentNullException.ThrowIfNull(character);
		if (slot == EquipmentSlot.None)
			return false;

		var removed = character.Unequip(slot);
		if (removed is null)
			return false;

		AddItem(removed);
		return true;
	}

	public bool TryTrade(IReadOnlyCollection<ItemDefinition> giveItems, IReadOnlyCollection<ItemDefinition> receiveItems, out int netPayment)
	{
		ArgumentNullException.ThrowIfNull(giveItems);
		ArgumentNullException.ThrowIfNull(receiveItems);

		netPayment = 0;
		var giveEntries = new List<ItemEntry>();
		foreach (var item in giveItems)
		{
			if (item is null)
				throw new ArgumentException("Trade items cannot be null.", nameof(giveItems));
			AddToEntries(giveEntries, item, 1);
		}

		var receiveTotal = 0;
		foreach (var item in receiveItems)
		{
			if (item is null)
				throw new ArgumentException("Trade items cannot be null.", nameof(receiveItems));
			receiveTotal += item.Price;
		}

		var giveTotal = 0;
		foreach (var entry in giveEntries)
		{
			if (GetCount(entry.Item) < entry.Count)
				return false;
			giveTotal += entry.Item.SellPrice * entry.Count;
		}

		netPayment = receiveTotal - giveTotal;
		if (Gold < netPayment)
			return false;

		foreach (var entry in giveEntries)
			RemoveItem(entry.Item, entry.Count);
		foreach (var item in receiveItems)
			AddItem(item);
		Gold -= netPayment;
		return true;
	}

	private static ItemEntry FindEntry(IReadOnlyList<ItemEntry> entries, ItemDefinition item)
	{
		foreach (var entry in entries)
		{
			if (ReferenceEquals(entry.Item, item) || string.Equals(entry.Item.Id, item.Id, StringComparison.Ordinal))
				return entry;
		}

		return null;
	}

	private static void AddToEntries(List<ItemEntry> entries, ItemDefinition item, int count)
	{
		var entry = FindEntry(entries, item);
		if (entry is null)
			entries.Add(new ItemEntry(item, count));
		else
			entry.Count += count;
	}
}
