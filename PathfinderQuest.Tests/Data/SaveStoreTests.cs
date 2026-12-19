using System.Text.Json;
using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Data;

public sealed class SaveStoreTests : IDisposable
{
	private readonly string _directory;

	public SaveStoreTests()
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
	public void ListSaveNames_ReturnsSortedNames()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);
		Assert.Empty(store.ListSaveNames());

		store.Save("Chapter Two", CreateCharacter(data, "Two"));
		store.Save("alpha", CreateCharacter(data, "Alpha"));

		Assert.Equal(new[] { "alpha", "Chapter Two" }, store.ListSaveNames());
		Assert.True(store.Exists("Chapter Two"));
		Assert.False(store.Exists("missing"));
	}

	[Fact]
	public void SaveAndLoad_RoundTripsPathfinderCharacter()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);
		var character = CreateCharacter(data, "Aria");

		store.Save("Aria Save", character);

		Assert.True(store.Exists("Aria Save"));
		Assert.False(store.Exists("Other Save"));
		var before = DateTime.UtcNow.AddSeconds(-5);
		var loadedData = store.LoadData("Aria Save", data);
		Assert.True(loadedData.SavedAt >= before);
		Assert.True(loadedData.SavedAt <= DateTime.UtcNow.AddSeconds(5));
		var loaded = loadedData.Character;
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

		var json = File.ReadAllText(Path.Combine(_directory, "Aria Save.json"));
		Assert.Contains("\"dexterity\": 2", json);
	}

	[Fact]
	public void SaveAndLoad_RoundTripsFullGameState()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);
		var character = CreateCharacter(data, "Aria");
		var torch = data.Items.Single(item => item.Id == "torch");
		var dagger = data.Items.Single(item => item.Id == "dagger");
		var leatherArmor = data.Items.Single(item => item.Id == "leather-armor");
		var trouble = data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds");
		var temple = data.Quests.Single(quest => quest.Id == "temple-blessing");
		var snapshot = new SaveData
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
			StoryFlags = new[] { "chapter1-intro-seen", "westwatch-seal-awake" },
			PlayedScenes = new[] { "chapter1-intro" },
			TriggeredTriggers = new[] { "overworld:shrine-awakening" },
			Equipment = new[]
			{
				new EquipmentEntry(SaveData.HeroOwnerId, EquipmentSlot.Armor, leatherArmor),
				new EquipmentEntry("brann-ironfoot", EquipmentSlot.Weapon, dagger)
			},
			Quests = new[]
			{
				new QuestEntry(trouble, 1, false),
				new QuestEntry(temple, 1, true)
			}
		};

		store.Save("Full Save", snapshot);
		var loaded = store.LoadData("Full Save", data);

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
		Assert.Equal(snapshot.StoryFlags, loaded.StoryFlags);
		Assert.Equal(snapshot.PlayedScenes, loaded.PlayedScenes);
		Assert.Equal(snapshot.TriggeredTriggers, loaded.TriggeredTriggers);
		Assert.Equal(2, loaded.Equipment.Length);
		Assert.Same(leatherArmor, loaded.Equipment.Single(entry => entry.OwnerId == SaveData.HeroOwnerId).Item);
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

		var json = File.ReadAllText(Path.Combine(_directory, "Full Save.json"));
		Assert.Contains("\"mapId\": \"millbrook\"", json);
		Assert.Contains("\"savedAt\"", json);
		Assert.NotEqual(default, loaded.SavedAt);
	}

	[Fact]
	public void SaveAndLoadData_RoundTripsRecruitedCompanions()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);
		var saveData = new SaveData
		{
			Character = CreateCharacter(data, "Aria"),
			Companions = new[] { "brann-ironfoot", "pip-quickfingers" }
		};

		store.Save("Party Save", saveData);
		var loaded = store.LoadData("Party Save", data);

		Assert.Equal("Aria", loaded.Character.Name);
		Assert.Equal(saveData.Companions, loaded.Companions);
	}

	[Fact]
	public void SaveAndLoad_RoundTripsProgressionAndLeaderRewards()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);
		var hero = CreateCharacter(data, "Aria");
		ProgressionRules.AwardExperience(hero, data.Progression, 120);
		var heroFeat = data.Feats.First(candidate => !hero.Feats.Contains(candidate));
		var heroAbility = data.Abilities.First(candidate => candidate.Kind != CombatAbilityKind.Consumable && !hero.Abilities.Contains(candidate));
		Assert.True(hero.TryChooseFeat(heroFeat));
		Assert.True(hero.TryChooseAbility(heroAbility));

		var companionFeat = data.Feats.First(candidate => candidate.Id == "fleet");
		var companionAbility = data.Abilities.Single(candidate => candidate.Id == "magic-missile");
		var snapshot = new SaveData
		{
			Character = hero,
			Companions = new[] { "brann-ironfoot" },
			CompanionProgress = new[]
			{
				new CompanionProgressEntry(
					"brann-ironfoot",
					2,
					150,
					1,
					0,
					new[] { companionFeat },
					new[] { companionAbility })
			}
		};

		store.Save("Progress Save", snapshot);
		var loaded = store.LoadData("Progress Save", data);

		Assert.Equal(2, loaded.Character.Level);
		Assert.Equal(120, loaded.Character.ExperiencePoints);
		Assert.Equal(0, loaded.Character.PendingFeatChoices);
		Assert.Equal(0, loaded.Character.PendingAbilityChoices);
		Assert.Contains(heroFeat, loaded.Character.Feats);
		Assert.Same(heroAbility, loaded.Character.SelectedAbilities.Single());

		var entry = Assert.Single(loaded.CompanionProgress);
		Assert.Equal("brann-ironfoot", entry.OwnerId);
		Assert.Equal(2, entry.Level);
		Assert.Equal(150, entry.ExperiencePoints);
		Assert.Equal(1, entry.PendingFeatChoices);
		Assert.Equal(0, entry.PendingAbilityChoices);
		Assert.Same(companionFeat, Assert.Single(entry.Feats));
		Assert.Same(companionAbility, Assert.Single(entry.Abilities));
	}

	[Fact]
	public void BuildRestartData_KeepsOnlyHeroWithFreshStartState()
	{
		var data = LoadData();
		var hero = CreateCharacter(data, "Aria");
		var armor = data.Items.First(item => item.Slot == EquipmentSlot.Armor);
		hero.Equip(armor);
		ProgressionRules.AwardExperience(hero, data.Progression, 120);
		var quest = data.Quests[0];
		var original = new SaveData
		{
			Character = hero,
			Companions = new[] { "brann-ironfoot" },
			Gold = 999,
			Items = new[] { new ItemEntry(armor, 1) },
			MapId = "millbrook",
			TileX = 7,
			TileY = 8,
			Facing = FacingDirection.Left,
			OpenedLootPoints = new[] { "gloomroot-cave:gloomroot-west-chest" },
			StoryFlags = new[] { "chapter1-intro-seen" },
			PlayedScenes = new[] { "chapter1-intro" },
			TriggeredTriggers = new[] { "overworld:shrine-awakening" },
			Equipment = new[] { new EquipmentEntry(SaveData.HeroOwnerId, EquipmentSlot.Armor, armor) },
			Quests = new[] { new QuestEntry(quest, 1, false) },
			CompanionProgress = new[]
			{
				new CompanionProgressEntry("brann-ironfoot", 2, 110, 0, 0, Array.Empty<FeatDefinition>(), Array.Empty<CombatAbilityDefinition>())
			}
		};

		var fresh = PQ.BuildRestartData(original, data.Settings.StartingGold);

		Assert.Same(hero, fresh.Character);
		Assert.Equal(2, fresh.Character.Level);
		Assert.Empty(fresh.Character.Equipment);
		Assert.Equal(data.Settings.StartingGold, fresh.Gold);
		Assert.Equal("hearthglen", fresh.MapId);
		Assert.Equal(9, fresh.TileX);
		Assert.Equal(5, fresh.TileY);
		Assert.Equal(FacingDirection.Down, fresh.Facing);
		Assert.Empty(fresh.Companions);
		Assert.Empty(fresh.Items);
		Assert.Empty(fresh.OpenedLootPoints);
		Assert.Empty(fresh.StoryFlags);
		Assert.Empty(fresh.PlayedScenes);
		Assert.Empty(fresh.TriggeredTriggers);
		Assert.Empty(fresh.Equipment);
		Assert.Empty(fresh.Quests);
		Assert.Empty(fresh.CompanionProgress);
	}

	[Fact]
	public void LoadData_LegacyCharacterOnlyFormat_ReturnsDefaults()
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
		File.WriteAllText(Path.Combine(_directory, "old-save.json"), legacyJson);
		var store = new SaveStore(_directory);

		var loaded = store.LoadData("old-save", data);

		Assert.Equal("Old Hero", loaded.Character.Name);
		Assert.NotEqual(default, loaded.SavedAt);
		Assert.Empty(loaded.Companions);
		Assert.Equal(data.Settings.StartingGold, loaded.Gold);
		Assert.Empty(loaded.Items);
		Assert.Equal("hearthglen", loaded.MapId);
		Assert.Equal(9, loaded.TileX);
		Assert.Equal(5, loaded.TileY);
		Assert.Equal(FacingDirection.Down, loaded.Facing);
		Assert.Empty(loaded.OpenedLootPoints);
		Assert.Empty(loaded.StoryFlags);
		Assert.Empty(loaded.PlayedScenes);
		Assert.Empty(loaded.TriggeredTriggers);
		Assert.Empty(loaded.Equipment);
		Assert.Empty(loaded.Quests);
	}

	[Fact]
	public void Save_OverwritesExistingSaveWithSameName()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);
		store.Save("Same Name", CreateCharacter(data, "First"));
		store.Save("Same Name", CreateCharacter(data, "Second"));

		Assert.Equal("Second", store.Load("Same Name", data).Name);
		Assert.Equal(new[] { "Same Name" }, store.ListSaveNames());
	}

	[Fact]
	public void Delete_RemovesSave()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);
		store.Save("Delete Me", CreateCharacter(data, "Aria"));

		store.Delete("Delete Me");

		Assert.False(store.Exists("Delete Me"));
		Assert.Empty(store.ListSaveNames());
		store.Delete("Delete Me");
	}

	[Fact]
	public void Validation_RejectsInvalidSaveNames()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);

		Assert.Throws<ArgumentException>(() => store.Exists(""));
		Assert.Throws<ArgumentException>(() => store.Exists("   "));
		Assert.Throws<ArgumentException>(() => store.Load("bad/name", data));
		Assert.Throws<ArgumentException>(() => store.Save("bad/name", CreateCharacter(data, "Aria")));
		Assert.Throws<ArgumentException>(() => store.Delete("bad:name"));
		Assert.False(SaveStore.TryValidateName("trailing.", out _));
		Assert.False(SaveStore.TryValidateName(new string('a', 81), out _));
		Assert.True(SaveStore.TryValidateName("  Valid Name  ", out _));
		Assert.Equal("Valid Name", SaveStore.NormalizeName("  Valid Name  "));
	}

	[Fact]
	public void Load_MissingSave_ThrowsFileNotFound()
	{
		var data = LoadData();
		var store = new SaveStore(_directory);

		Assert.Throws<FileNotFoundException>(() => store.Load("Missing", data));
	}

	[Fact]
	public void Load_CorruptedSave_ThrowsJsonException()
	{
		var data = LoadData();
		Directory.CreateDirectory(_directory);
		File.WriteAllText(Path.Combine(_directory, "broken.json"), "{ not json");
		var store = new SaveStore(_directory);

		Assert.ThrowsAny<JsonException>(() => store.Load("broken", data));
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
