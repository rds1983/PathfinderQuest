using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class ItemDefinitionTests
{
	[Fact]
	public void EnsureValid_RejectsMalformedItem()
	{
		var item = new ItemDefinition
		{
			Id = "",
			Name = "",
			Description = "",
			Kind = ItemKind.Weapon,
			Price = -1,
			ArmorClassBonus = -1
		};

		var ex = Assert.Throws<InvalidDataException>(() => item.EnsureValid());
		Assert.Contains("id", ex.Message);
		Assert.Contains("name", ex.Message);
		Assert.Contains("description", ex.Message);
		Assert.Contains("price", ex.Message);
		Assert.Contains("armorClassBonus", ex.Message);
		Assert.Contains("damage", ex.Message);
	}

	[Fact]
	public void EnsureValid_AcceptsValidEquipmentAndMapsSlots()
	{
		var weapon = new ItemDefinition
		{
			Id = "sword",
			Name = "Sword",
			Description = "A sword.",
			Kind = ItemKind.Weapon,
			Price = 10,
			Damage = "1d8 slashing"
		};
		var armor = new ItemDefinition
		{
			Id = "armor",
			Name = "Armor",
			Description = "Armor.",
			Kind = ItemKind.Armor,
			Price = 10,
			ArmorClassBonus = 2
		};
		var gear = new ItemDefinition
		{
			Id = "rope",
			Name = "Rope",
			Description = "Rope.",
			Kind = ItemKind.Gear,
			Price = 5
		};

		weapon.EnsureValid();
		armor.EnsureValid();
		gear.EnsureValid();
		Assert.Equal(EquipmentSlot.Weapon, weapon.Slot);
		Assert.Equal(EquipmentSlot.Armor, armor.Slot);
		Assert.Equal(EquipmentSlot.None, gear.Slot);
	}
}
