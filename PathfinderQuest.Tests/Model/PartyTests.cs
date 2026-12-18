using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class PartyTests
{
	[Fact]
	public void Party_StartsWithHero_AndRecruitsUpToMaxSize()
	{
		var data = LoadData();
		var party = new Party(data.Settings.MaxPartySize);

		party.AddHero(CreateCharacter(data, data.Companions[0].Name));

		Assert.Single(party.Members);
		Assert.Equal(4, party.MaxSize);
		Assert.False(party.IsFull);

		var companions = data.Companions;
		Assert.True(party.TryRecruit(CompanionBuilder.Create(data, companions[1]), companions[1].Id));
		Assert.True(party.TryRecruit(CompanionBuilder.Create(data, companions[2]), companions[2].Id));
		Assert.Equal(3, party.Members.Count);
		Assert.True(party.HasCompanion(companions[1].Id));
		Assert.Equal(2, party.CompanionIds.Count);
		Assert.False(party.IsFull);

		// Same companion cannot be recruited twice.
		Assert.False(party.TryRecruit(CompanionBuilder.Create(data, companions[1]), companions[1].Id));
		Assert.Equal(3, party.Members.Count);

		// Fourth slot accepts one more member, then the party is full.
		Assert.True(party.TryRecruit(CreateCharacter(data, "Fourth"), "fourth"));
		Assert.True(party.IsFull);
		Assert.False(party.TryRecruit(CreateCharacter(data, "Fifth"), "fifth"));
		Assert.Equal(4, party.Members.Count);
	}

	[Fact]
	public void Party_RejectsInvalidInputs()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new Party(0));
		var data = LoadData();
		var party = new Party(4);
		Assert.Throws<ArgumentNullException>(() => party.AddHero(null));
		Assert.Throws<ArgumentNullException>(() => party.TryRecruit(null, "id"));
		Assert.Throws<ArgumentException>(() => party.TryRecruit(CreateCharacter(data, "Test"), " "));
	}

	[Fact]
	public void AllCompanions_BuildValidUniqueCharacters()
	{
		var data = LoadData();

		var ids = new HashSet<string>(StringComparer.Ordinal);
		foreach (var companion in data.Companions)
		{
			Assert.True(ids.Add(companion.Id));
			var character = CompanionBuilder.Create(data, companion);
			Assert.Equal(companion.Name, character.Name);
			Assert.Equal(companion.Build.AncestryId, character.Ancestry.Id);
			Assert.Equal(companion.Build.ClassId, character.Class.Id);
			Assert.True(character.MaxHitPoints > 0);
		}
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}

	private static PathfinderCharacter CreateCharacter(GameData data, string name)
	{
		var definition = data.Companions[0];
		return CompanionBuilder.Create(data, new CompanionDefinition
		{
			Id = definition.Id,
			Name = name,
			Title = definition.Title,
			Description = definition.Description,
			RecruitDialogue = definition.RecruitDialogue,
			Build = definition.Build
		});
	}
}
