using System.Text.Json;
using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Data;

public sealed class SaveSlotStoreTests : IDisposable
{
	private readonly string _directory;

	public SaveSlotStoreTests()
	{
		_directory = Path.Combine(Path.GetTempPath(), "PathfinderQuestTests", Guid.NewGuid().ToString("N"), "Saves");
	}

	public void Dispose()
	{
		var root = Directory.GetParent(_directory);
		if (root is not null && root.Exists)
			root.Delete(recursive: true);
	}

	[Fact]
	public void IsUsed_ReturnsFalseForEmptySlots()
	{
		var store = new SaveSlotStore(_directory);

		for (var slot = 1; slot <= SaveSlotStore.SlotCount; slot++)
			Assert.False(store.IsUsed(slot));
	}

	[Fact]
	public void SaveAndLoad_RoundTripsPathfinderCharacter()
	{
		var data = LoadData();
		var store = new SaveSlotStore(_directory);
		var character = CreateCharacter(data, "Aria");

		store.Save(3, character);

		Assert.True(store.IsUsed(3));
		Assert.False(store.IsUsed(4));
		var loaded = store.Load(3, data);
		Assert.Equal(character.Name, loaded.Name);
		Assert.Equal(character.Ancestry.Id, loaded.Ancestry.Id);
		Assert.Equal(character.Heritage.Id, loaded.Heritage.Id);
		Assert.Equal(character.Background.Id, loaded.Background.Id);
		Assert.Equal(character.Class.Id, loaded.Class.Id);
		Assert.Equal(character.KeyAbility, loaded.KeyAbility);
		foreach (var ability in Enum.GetValues<Ability>())
			Assert.Equal(character.AbilityScores[ability], loaded.AbilityScores[ability]);
		Assert.Equal(character.GetSkillProficiency(Skill.Religion), loaded.GetSkillProficiency(Skill.Religion));
		Assert.Equal(character.GetSkillProficiency(Skill.Arcana), loaded.GetSkillProficiency(Skill.Arcana));
		Assert.Equal(character.GetSkillProficiency(Skill.Crafting), loaded.GetSkillProficiency(Skill.Crafting));
		Assert.Equal(character.MaxHitPoints, loaded.MaxHitPoints);

		var json = File.ReadAllText(Path.Combine(_directory, "slot-3.json"));
		Assert.Contains("\"dexterity\": 2", json);
	}

	[Fact]
	public void SaveAndLoad_RoundTripsFullGameState()
	{
		var data = LoadData();
		var store = new SaveSlotStore(_directory);
		var character = CreateCharacter(data, "Aria");
		var torch = data.Items.Single(item => item.Id == "torch");
		var dagger = data.Items.Single(item => item.Id == "dagger");
		var leatherArmor = data.Items.Single(item => item.Id == "leather-armor");
		var trouble = data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds");
		var temple = data.Quests.Single(quest => quest.Id == "temple-blessing");
		var snapshot = new SaveSlotData
		{
			Character = character,
			Companions = new[] { "brann-ironfoot" },
			Gold = 77,
			Items = new[] { new ItemEntry(torch, 2), new ItemEntry(dagger, 1) },
			MapId = "millbrook",
			TileX = 9,
			TileY = 10,
			Facing = FacingDirection.Left,
			OpenedLootPoints = new[] { "gloomroot-cave:gloomroot-west-chest" },
			Equipment = new[]
			{
				new EquipmentEntry(SaveSlotData.HeroOwnerId, EquipmentSlot.Armor, leatherArmor),
				new EquipmentEntry("brann-ironfoot", EquipmentSlot.Weapon, dagger)
			},
			Quests = new[]
			{
				new QuestEntry(trouble, 1, false),
				new QuestEntry(temple, 1, true)
			}
		};

		store.Save(4, snapshot);
		var loaded = store.LoadData(4, data);

		Assert.Equal("Aria", loaded.Character.Name);
		Assert.Equal(snapshot.Companions, loaded.Companions);
		Assert.Equal(77, loaded.Gold);
		Assert.Equal(2, loaded.Items.Length);
		Assert.Same(torch, loaded.Items.Single(entry => entry.Item.Id == "torch").Item);
		Assert.Equal(2, loaded.Items.Single(entry => entry.Item.Id == "torch").Count);
		Assert.Equal("millbrook", loaded.MapId);
		Assert.Equal(9, loaded.TileX);
		Assert.Equal(10, loaded.TileY);
		Assert.Equal(FacingDirection.Left, loaded.Facing);
		Assert.Equal(snapshot.OpenedLootPoints, loaded.OpenedLootPoints);
		Assert.Equal(2, loaded.Equipment.Length);
		Assert.Same(leatherArmor, loaded.Equipment.Single(entry => entry.OwnerId == SaveSlotData.HeroOwnerId).Item);
		Assert.Same(dagger, loaded.Equipment.Single(entry => entry.OwnerId == "brann-ironfoot").Item);
		Assert.Equal(2, loaded.Quests.Length);
		var loadedTrouble = loaded.Quests.Single(entry => entry.Quest.Id == "trouble-in-the-wilds");
		Assert.Same(trouble, loadedTrouble.Quest);
		Assert.Equal(1, loadedTrouble.CompletedObjectives);
		Assert.False(loadedTrouble.IsCompleted);
		var loadedTemple = loaded.Quests.Single(entry => entry.Quest.Id == "temple-blessing");
		Assert.Same(temple, loadedTemple.Quest);
		Assert.True(loadedTemple.IsCompleted);
		Assert.Equal(1, loadedTemple.CompletedObjectives);

		var json = File.ReadAllText(Path.Combine(_directory, "slot-4.json"));
		Assert.Contains("\"mapId\": \"millbrook\"", json);
	}

	[Fact]
	public void SaveAndLoadData_RoundTripsRecruitedCompanions()
	{
		var data = LoadData();
		var store = new SaveSlotStore(_directory);
		var slotData = new SaveSlotData
		{
			Character = CreateCharacter(data, "Aria"),
			Companions = new[] { "brann-ironfoot", "pip-quickfingers" }
		};

		store.Save(7, slotData);
		var loaded = store.LoadData(7, data);

		Assert.Equal("Aria", loaded.Character.Name);
		Assert.Equal(slotData.Companions, loaded.Companions);
	}

	[Fact]
	public void LoadData_LegacyCharacterOnlyFormat_ReturnsNoCompanions()
	{
		var data = LoadData();
		Directory.CreateDirectory(_directory);
		const string legacyJson = """
			{
				"name": "Old Hero",
				"ancestryId": "human",
				"heritageId": "human-skilled",
				"backgroundId": "acolyte",
				"classId": "wizard",
				"keyAbility": "intelligence",
				"abilityBoosts": { "strength": 2, "dexterity": 2, "constitution": 1, "charisma": 1 },
				"trainedSkills": ["arcana", "crafting"]
			}
			""";
		File.WriteAllText(Path.Combine(_directory, "slot-6.json"), legacyJson);
		var store = new SaveSlotStore(_directory);

		var loaded = store.LoadData(6, data);

		Assert.Equal("Old Hero", loaded.Character.Name);
		Assert.Empty(loaded.Companions);
		Assert.Equal(data.Settings.StartingGold, loaded.Gold);
		Assert.Empty(loaded.Items);
		Assert.Equal("first-town", loaded.MapId);
		Assert.Equal(9, loaded.TileX);
		Assert.Equal(5, loaded.TileY);
		Assert.Equal(FacingDirection.Down, loaded.Facing);
		Assert.Empty(loaded.OpenedLootPoints);
		Assert.Empty(loaded.Equipment);
		Assert.Empty(loaded.Quests);
	}

	[Fact]
	public void Save_OverwritesExistingSlot()
	{
		var data = LoadData();
		var store = new SaveSlotStore(_directory);
		store.Save(1, CreateCharacter(data, "First"));
		store.Save(1, CreateCharacter(data, "Second"));

		Assert.Equal("Second", store.Load(1, data).Name);
	}

	[Fact]
	public void Validation_RejectsInvalidSlotNumbers()
	{
		var data = LoadData();
		var store = new SaveSlotStore(_directory);

		Assert.Throws<ArgumentOutOfRangeException>(() => store.IsUsed(0));
		Assert.Throws<ArgumentOutOfRangeException>(() => store.IsUsed(SaveSlotStore.SlotCount + 1));
		Assert.Throws<ArgumentOutOfRangeException>(() => store.Load(0, data));
		Assert.Throws<ArgumentOutOfRangeException>(() => store.Save(11, CreateCharacter(data, "Aria")));
	}

	[Fact]
	public void Load_EmptySlot_ThrowsFileNotFound()
	{
		var data = LoadData();
		var store = new SaveSlotStore(_directory);

		Assert.Throws<FileNotFoundException>(() => store.Load(2, data));
	}

	[Fact]
	public void Load_CorruptedSlot_ThrowsJsonException()
	{
		var data = LoadData();
		Directory.CreateDirectory(_directory);
		File.WriteAllText(Path.Combine(_directory, "slot-5.json"), "{ not json");
		var store = new SaveSlotStore(_directory);

		Assert.ThrowsAny<JsonException>(() => store.Load(5, data));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}

	private static PathfinderCharacter CreateCharacter(GameData data, string name)
	{
		return CharacterBuilder.Create(
			data,
			name,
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
