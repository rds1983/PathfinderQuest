using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class InventoryTests
{
	[Fact]
	public void GoldAndItemTransactions_TrackQuantitiesAndRejectInvalidAmounts()
	{
		var data = LoadData();
		var torch = data.Items.Single(item => item.Id == "torch");
		var inventory = new Inventory(10);

		Assert.Equal(10, inventory.Gold);
		Assert.True(inventory.TrySpendGold(4));
		Assert.Equal(6, inventory.Gold);
		Assert.False(inventory.TrySpendGold(7));
		Assert.Equal(6, inventory.Gold);

		inventory.AddGold(4);
		inventory.AddItem(torch, 2);
		Assert.Equal(2, inventory.GetCount(torch));
		Assert.True(inventory.RemoveItem(torch));
		Assert.Equal(1, inventory.GetCount(torch));
		Assert.False(inventory.RemoveItem(torch, 2));
		Assert.Equal(1, inventory.GetCount(torch));
		Assert.Throws<ArgumentOutOfRangeException>(() => inventory.AddGold(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => inventory.AddItem(torch, 0));
	}

	[Fact]
	public void TryBuy_SpendsGoldAndAddsItem_OrFailsWithoutChanges()
	{
		var data = LoadData();
		var dagger = data.Items.Single(item => item.Id == "dagger");
		var inventory = new Inventory(25);

		Assert.True(inventory.TryBuy(dagger));
		Assert.Equal(5, inventory.Gold);
		Assert.Equal(1, inventory.GetCount(dagger));

		Assert.False(inventory.TryBuy(dagger));
		Assert.Equal(5, inventory.Gold);
		Assert.Equal(1, inventory.GetCount(dagger));
	}

	[Fact]
	public void EquipAndUnequip_UpdatesArmorClassAndReturnsItemsToInventory()
	{
		var data = LoadData();
		var hero = CreateHero(data);
		var inventory = new Inventory(0);
		var leatherArmor = data.Items.Single(item => item.Id == "leather-armor");
		var woodenShield = data.Items.Single(item => item.Id == "wooden-shield");
		var torch = data.Items.Single(item => item.Id == "torch");
		var baseArmorClass = hero.ArmorClass;

		inventory.AddItem(leatherArmor);
		inventory.AddItem(woodenShield);
		inventory.AddItem(torch);

		Assert.True(inventory.TryEquip(hero, leatherArmor));
		Assert.Equal(0, inventory.GetCount(leatherArmor));
		Assert.Same(leatherArmor, hero.Equipment[EquipmentSlot.Armor]);
		Assert.Equal(baseArmorClass + 2, hero.ArmorClass);

		Assert.True(inventory.TryEquip(hero, woodenShield));
		Assert.Equal(baseArmorClass + 4, hero.ArmorClass);
		Assert.False(inventory.TryEquip(hero, torch));
		Assert.Equal(2, hero.Equipment.Count);

		var betterArmor = new ItemDefinition
		{
			Id = "test-armor",
			Name = "Test Armor",
			Description = "Test armor.",
			Kind = ItemKind.Armor,
			ArmorClassBonus = 3
		};
		inventory.AddItem(betterArmor);
		Assert.True(inventory.TryEquip(hero, betterArmor));
		Assert.Same(betterArmor, hero.Equipment[EquipmentSlot.Armor]);
		Assert.Equal(1, inventory.GetCount(leatherArmor));
		Assert.Equal(baseArmorClass + 5, hero.ArmorClass);

		Assert.True(inventory.TryUnequip(hero, EquipmentSlot.Shield));
		Assert.Equal(1, inventory.GetCount(woodenShield));
		Assert.Equal(baseArmorClass + 3, hero.ArmorClass);
		Assert.False(inventory.TryUnequip(hero, EquipmentSlot.Shield));
	}

	[Fact]
	public void TryTrade_ExchangesItemsAndHandlesPaymentDirection()
	{
		var data = LoadData();
		var dagger = data.Items.Single(item => item.Id == "dagger");
		var rations = data.Items.Single(item => item.Id == "rations");
		var leatherArmor = data.Items.Single(item => item.Id == "leather-armor");
		var inventory = new Inventory(100);
		inventory.AddItem(dagger);

		Assert.True(inventory.TryTrade(new[] { dagger }, new[] { rations }, out var traderPays));
		Assert.Equal(-5, traderPays);
		Assert.Equal(105, inventory.Gold);
		Assert.Equal(0, inventory.GetCount(dagger));
		Assert.Equal(1, inventory.GetCount(rations));

		inventory.AddItem(dagger);
		Assert.True(inventory.TryTrade(new[] { dagger }, new[] { leatherArmor }, out var playerPays));
		Assert.Equal(90, playerPays);
		Assert.Equal(15, inventory.Gold);
		Assert.Equal(0, inventory.GetCount(dagger));
		Assert.Equal(1, inventory.GetCount(leatherArmor));

		var poor = new Inventory(10);
		Assert.False(poor.TryTrade(Array.Empty<ItemDefinition>(), new[] { dagger }, out var shortfall));
		Assert.Equal(20, shortfall);
		Assert.Equal(10, poor.Gold);
		Assert.Equal(0, poor.GetCount(dagger));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}

	private static PathfinderCharacter CreateHero(GameData data)
	{
		return CharacterBuilder.Create(
			data,
			"Aria",
			"human",
			"human-skilled",
			"acolyte",
			"wizard",
			Ability.Intelligence,
			new Dictionary<Ability, int>
			{
				[Ability.Strength] = 2,
				[Ability.Dexterity] = 2,
				[Ability.Constitution] = 1,
				[Ability.Charisma] = 1
			},
			new[] { Skill.Arcana, Skill.Crafting });
	}
}
