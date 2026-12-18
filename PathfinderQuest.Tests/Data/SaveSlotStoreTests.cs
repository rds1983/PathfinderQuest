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
	public void SaveAndLoad_RoundTripsCharacterBuildRequest()
	{
		var store = new SaveSlotStore(_directory);
		var request = new CharacterBuildRequest
		{
			Name = "Aria",
			AncestryId = "human",
			HeritageId = "human-skilled",
			BackgroundId = "acolyte",
			ClassId = "wizard",
			KeyAbility = Ability.Intelligence,
			AbilityBoosts = new Dictionary<Ability, int>
			{
				[Ability.Strength] = 2,
				[Ability.Dexterity] = 2,
				[Ability.Constitution] = 1,
				[Ability.Charisma] = 1
			},
			TrainedSkills = new[] { Skill.Arcana, Skill.Crafting }
		};

		store.Save(3, request);

		Assert.True(store.IsUsed(3));
		Assert.False(store.IsUsed(4));
		var loaded = store.Load(3);
		Assert.Equal(request.Name, loaded.Name);
		Assert.Equal(request.AncestryId, loaded.AncestryId);
		Assert.Equal(request.HeritageId, loaded.HeritageId);
		Assert.Equal(request.BackgroundId, loaded.BackgroundId);
		Assert.Equal(request.ClassId, loaded.ClassId);
		Assert.Equal(request.KeyAbility, loaded.KeyAbility);
		Assert.Equal(request.AbilityBoosts.Count, loaded.AbilityBoosts.Count);
		foreach (var pair in request.AbilityBoosts)
			Assert.Equal(pair.Value, loaded.AbilityBoosts[pair.Key]);
		Assert.Equal(request.TrainedSkills, loaded.TrainedSkills);

		var json = File.ReadAllText(Path.Combine(_directory, "slot-3.json"));
		Assert.Contains("\"dexterity\": 2", json);
	}

	[Fact]
	public void SaveAndLoadData_RoundTripsRecruitedCompanions()
	{
		var store = new SaveSlotStore(_directory);
		var slotData = new SaveSlotData
		{
			Character = new CharacterBuildRequest { Name = "Aria", KeyAbility = Ability.Intelligence },
			Companions = new[] { "brann-ironfoot", "pip-quickfingers" }
		};

		store.Save(7, slotData);
		var loaded = store.LoadData(7);

		Assert.Equal("Aria", loaded.Character.Name);
		Assert.Equal(slotData.Companions, loaded.Companions);
	}

	[Fact]
	public void LoadData_LegacyCharacterOnlyFormat_ReturnsNoCompanions()
	{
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

		var data = store.LoadData(6);

		Assert.Equal("Old Hero", data.Character.Name);
		Assert.Empty(data.Companions);
	}

	[Fact]
	public void Save_OverwritesExistingSlot()
	{
		var store = new SaveSlotStore(_directory);
		store.Save(1, new CharacterBuildRequest { Name = "First", KeyAbility = Ability.Strength });
		store.Save(1, new CharacterBuildRequest { Name = "Second", KeyAbility = Ability.Dexterity });

		Assert.Equal("Second", store.Load(1).Name);
	}

	[Fact]
	public void Validation_RejectsInvalidSlotNumbers()
	{
		var store = new SaveSlotStore(_directory);

		Assert.Throws<ArgumentOutOfRangeException>(() => store.IsUsed(0));
		Assert.Throws<ArgumentOutOfRangeException>(() => store.IsUsed(SaveSlotStore.SlotCount + 1));
		Assert.Throws<ArgumentOutOfRangeException>(() => store.Load(0));
		Assert.Throws<ArgumentOutOfRangeException>(() => store.Save(11, new CharacterBuildRequest()));
	}

	[Fact]
	public void Load_EmptySlot_ThrowsFileNotFound()
	{
		var store = new SaveSlotStore(_directory);

		Assert.Throws<FileNotFoundException>(() => store.Load(2));
	}

	[Fact]
	public void Load_CorruptedSlot_ThrowsJsonException()
	{
		Directory.CreateDirectory(_directory);
		File.WriteAllText(Path.Combine(_directory, "slot-5.json"), "{ not json");
		var store = new SaveSlotStore(_directory);

		Assert.ThrowsAny<JsonException>(() => store.Load(5));
	}
}
