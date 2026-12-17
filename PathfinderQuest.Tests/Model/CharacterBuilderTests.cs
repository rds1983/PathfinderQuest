using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class CharacterBuilderTests
{
	[Fact]
	public void Validate_ValidRequest_HasNoErrors()
	{
		var data = LoadData();

		var errors = CharacterBuilder.Validate(data, CreateValidRequest());

		Assert.Empty(errors);
	}

	[Fact]
	public void Create_ValidRequest_BuildsCharacterWithExpectedScoresAndStats()
	{
		var data = LoadData();
		var request = CreateValidRequest();

		var character = CharacterBuilder.Create(data, request);

		Assert.Equal("Aria", character.Name);
		Assert.Equal("human", character.Ancestry.Id);
		Assert.Equal("human-skilled", character.Heritage.Id);
		Assert.Equal("acolyte", character.Background.Id);
		Assert.Equal("wizard", character.Class.Id);
		Assert.Equal(Ability.Intelligence, character.KeyAbility);
		Assert.Equal(1, character.Level);

		Assert.Equal(14, character.AbilityScores[Ability.Strength]);
		Assert.Equal(14, character.AbilityScores[Ability.Dexterity]);
		Assert.Equal(12, character.AbilityScores[Ability.Constitution]);
		Assert.Equal(14, character.AbilityScores[Ability.Intelligence]);
		Assert.Equal(12, character.AbilityScores[Ability.Wisdom]);
		Assert.Equal(12, character.AbilityScores[Ability.Charisma]);

		Assert.Equal(15, character.MaxHitPoints);
		Assert.Equal(12, character.ArmorClass);
		Assert.Equal(4, character.Fortitude);
		Assert.Equal(5, character.Reflex);
		Assert.Equal(6, character.Will);
		Assert.Equal(4, character.Perception);

		Assert.Equal(ProficiencyRank.Trained, character.GetSkillProficiency(Skill.Religion));
		Assert.Equal(ProficiencyRank.Trained, character.GetSkillProficiency(Skill.Arcana));
		Assert.Equal(ProficiencyRank.Trained, character.GetSkillProficiency(Skill.Crafting));
		Assert.Equal(ProficiencyRank.Untrained, character.GetSkillProficiency(Skill.Athletics));
		Assert.Equal(4, character.GetSkillBonus(Skill.Religion));
		Assert.Equal(5, character.GetSkillBonus(Skill.Arcana));
		Assert.Equal(5, character.GetSkillBonus(Skill.Crafting));
		Assert.Equal(2, character.GetSkillBonus(Skill.Athletics));
		Assert.Single(character.Feats);
		Assert.Equal("student-of-the-canon", character.Feats[0].Id);
	}

	[Fact]
	public void Create_TrimsName()
	{
		var data = LoadData();
		var request = CreateValidRequest(name: "  Aria  ");

		var character = CharacterBuilder.Create(data, request);

		Assert.Equal("Aria", character.Name);
	}

	[Fact]
	public void Validate_MissingName_ReportsError()
	{
		var data = LoadData();

		var errors = CharacterBuilder.Validate(data, CreateValidRequest(name: "   "));

		Assert.Contains(errors, error => error.Contains("Name is required", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void Validate_UnknownSelections_ReportErrors()
	{
		var data = LoadData();
		var request = CreateValidRequest() with
		{
			AncestryId = "goblin",
			HeritageId = "goblin-x",
			BackgroundId = "nope",
			ClassId = "bard"
		};

		var errors = CharacterBuilder.Validate(data, request);

		Assert.Contains(errors, error => error.Contains("Unknown ancestry 'goblin'", StringComparison.Ordinal));
		Assert.Contains(errors, error => error.Contains("Unknown heritage 'goblin-x'", StringComparison.Ordinal));
		Assert.Contains(errors, error => error.Contains("Unknown background 'nope'", StringComparison.Ordinal));
		Assert.Contains(errors, error => error.Contains("Unknown class 'bard'", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_HeritageFromAnotherAncestry_ReportsError()
	{
		var data = LoadData();
		var request = CreateValidRequest() with
		{
			AncestryId = "dwarf",
			HeritageId = "elf-ancient",
			FreeAncestryBoosts = Array.Empty<Ability>(),
			KeyAbility = Ability.Intelligence
		};

		var errors = CharacterBuilder.Validate(data, request);

		Assert.Contains(errors, error => error.Contains("does not belong to ancestry 'dwarf'", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_InvalidKeyAbilityForClass_ReportsError()
	{
		var data = LoadData();
		var request = CreateValidRequest(keyAbility: Ability.Strength);

		var errors = CharacterBuilder.Validate(data, request);

		Assert.Contains(errors, error => error.Contains("not valid for class 'wizard'", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_WrongFreeAncestryBoostCount_ReportsError()
	{
		var data = LoadData();
		var request = CreateValidRequest() with
		{
			FreeAncestryBoosts = new[] { Ability.Strength }
		};

		var errors = CharacterBuilder.Validate(data, request);

		Assert.Contains(errors, error => error.Contains("Expected 2 free ancestry boost(s), got 1", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_DuplicateFreeAncestryBoosts_ReportError()
	{
		var data = LoadData();
		var request = CreateValidRequest() with
		{
			FreeAncestryBoosts = new[] { Ability.Strength, Ability.Strength }
		};

		var errors = CharacterBuilder.Validate(data, request);

		Assert.Contains(errors, error => error.Contains("Free ancestry boosts must target different abilities", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_WrongFreeAbilityBoostCount_ReportsError()
	{
		var data = LoadData();
		var request = CreateValidRequest() with
		{
			FreeAbilityBoosts = new[] { Ability.Strength, Ability.Dexterity, Ability.Constitution }
		};

		var errors = CharacterBuilder.Validate(data, request);

		Assert.Contains(errors, error => error.Contains("Expected 4 free ability boost(s), got 3", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_DuplicateFreeAbilityBoosts_ReportError()
	{
		var data = LoadData();
		var request = CreateValidRequest() with
		{
			FreeAbilityBoosts = new[] { Ability.Strength, Ability.Strength, Ability.Strength, Ability.Strength }
		};

		var errors = CharacterBuilder.Validate(data, request);

		Assert.Contains(errors, error => error.Contains("Free ability boosts must target different abilities", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_TrainedSkillErrors_Reported()
	{
		var data = LoadData();

		var wrongCount = CharacterBuilder.Validate(data, CreateValidRequest() with
		{
			TrainedSkills = new[] { Skill.Arcana }
		});
		Assert.Contains(wrongCount, error => error.Contains("Expected 2 trained skill choice(s), got 1", StringComparison.Ordinal));

		var duplicate = CharacterBuilder.Validate(data, CreateValidRequest() with
		{
			TrainedSkills = new[] { Skill.Arcana, Skill.Arcana }
		});
		Assert.Contains(duplicate, error => error.Contains("Trained skill choices must be different", StringComparison.Ordinal));

		var notClassSkill = CharacterBuilder.Validate(data, CreateValidRequest() with
		{
			TrainedSkills = new[] { Skill.Arcana, Skill.Athletics }
		});
		Assert.Contains(notClassSkill, error => error.Contains("not a class skill for class 'wizard'", StringComparison.Ordinal));

		var fromBackground = CharacterBuilder.Validate(data, CreateValidRequest() with
		{
			TrainedSkills = new[] { Skill.Religion, Skill.Arcana }
		});
		Assert.Contains(fromBackground, error => error.Contains("already trained by background 'acolyte'", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_AbilityScoreAboveEighteen_ReportsError()
	{
		var data = LoadData();
		var customAncestry = new AncestryDefinition
		{
			Id = "test-ancestry",
			Name = "Test Ancestry",
			Description = "Test ancestry.",
			HitPoints = 8,
			Size = CharacterSize.Medium,
			Speed = 25,
			AbilityBoosts = new[] { Ability.Strength },
			FreeAbilityBoosts = 1,
			AbilityFlaws = Array.Empty<Ability>(),
			Traits = new[] { "test" }
		};
		var customHeritage = new HeritageDefinition
		{
			Id = "test-heritage",
			Name = "Test Heritage",
			AncestryId = "test-ancestry",
			Description = "Test heritage."
		};
		var testData = data with
		{
			Ancestries = data.Ancestries.Append(customAncestry).ToArray(),
			Heritages = data.Heritages.Append(customHeritage).ToArray()
		};
		var request = new CharacterBuildRequest
		{
			Name = "Max",
			AncestryId = "test-ancestry",
			HeritageId = "test-heritage",
			BackgroundId = "warrior",
			ClassId = "fighter",
			KeyAbility = Ability.Strength,
			FreeAncestryBoosts = new[] { Ability.Strength },
			FreeAbilityBoosts = new[] { Ability.Strength, Ability.Dexterity, Ability.Constitution, Ability.Intelligence },
			TrainedSkills = new[] { Skill.Acrobatics, Skill.Stealth, Skill.Survival }
		};

		var errors = CharacterBuilder.Validate(testData, request);

		Assert.Contains(errors, error => error.Contains("exceeds 18", StringComparison.Ordinal));
	}

	[Fact]
	public void Create_InvalidRequest_ThrowsWithErrors()
	{
		var data = LoadData();
		var request = CreateValidRequest(name: "");

		var exception = Assert.Throws<CharacterValidationException>(() => CharacterBuilder.Create(data, request));

		Assert.NotEmpty(exception.Errors);
		Assert.Contains(exception.Errors, error => error.Contains("Name is required", StringComparison.Ordinal));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}

	private static CharacterBuildRequest CreateValidRequest(string name = "Aria", Ability keyAbility = Ability.Intelligence)
	{
		return new CharacterBuildRequest
		{
			Name = name,
			AncestryId = "human",
			HeritageId = "human-skilled",
			BackgroundId = "acolyte",
			ClassId = "wizard",
			KeyAbility = keyAbility,
			FreeAncestryBoosts = new[] { Ability.Strength, Ability.Dexterity },
			FreeAbilityBoosts = new[] { Ability.Strength, Ability.Dexterity, Ability.Constitution, Ability.Charisma },
			TrainedSkills = new[] { Skill.Arcana, Skill.Crafting }
		};
	}
}
