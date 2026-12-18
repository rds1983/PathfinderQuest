using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class CharacterBuilderTests
{
	[Fact]
	public void Validate_ValidRequest_HasNoErrors()
	{
		var data = LoadData();

		var errors = Validate(data);

		Assert.Empty(errors);
	}

	[Fact]
	public void Create_ValidRequest_BuildsCharacterWithExpectedScoresAndStats()
	{
		var data = LoadData();

		var character = Create(data);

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

		var character = Create(data, name: "  Aria  ");

		Assert.Equal("Aria", character.Name);
	}

	[Fact]
	public void Validate_MissingName_ReportsError()
	{
		var data = LoadData();

		var errors = Validate(data, name: "   ");

		Assert.Contains(errors, error => error.Contains("Name is required", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void Validate_UnknownSelections_ReportErrors()
	{
		var data = LoadData();

		var errors = Validate(data, ancestryId: "goblin", heritageId: "goblin-x", backgroundId: "nope", classId: "bard");

		Assert.Contains(errors, error => error.Contains("Unknown ancestry 'goblin'", StringComparison.Ordinal));
		Assert.Contains(errors, error => error.Contains("Unknown heritage 'goblin-x'", StringComparison.Ordinal));
		Assert.Contains(errors, error => error.Contains("Unknown background 'nope'", StringComparison.Ordinal));
		Assert.Contains(errors, error => error.Contains("Unknown class 'bard'", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_HeritageFromAnotherAncestry_ReportsError()
	{
		var data = LoadData();

		var errors = Validate(
			data,
			ancestryId: "dwarf",
			heritageId: "elf-ancient",
			abilityBoosts: new Dictionary<Ability, int>
			{
				[Ability.Strength] = 1,
				[Ability.Dexterity] = 1,
				[Ability.Constitution] = 1,
				[Ability.Charisma] = 1
			});

		Assert.Contains(errors, error => error.Contains("does not belong to ancestry 'dwarf'", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_InvalidKeyAbilityForClass_ReportsError()
	{
		var data = LoadData();

		var errors = Validate(data, keyAbility: Ability.Strength);

		Assert.Contains(errors, error => error.Contains("not valid for class 'wizard'", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_WrongAbilityPointCount_ReportsError()
	{
		var data = LoadData();

		var errors = Validate(data, abilityBoosts: new Dictionary<Ability, int>
		{
			[Ability.Strength] = 2,
			[Ability.Dexterity] = 1,
			[Ability.Constitution] = 1,
			[Ability.Intelligence] = 1
		});

		Assert.Contains(errors, error => error.Contains("Expected 6 ability point(s), got 5", StringComparison.Ordinal));
	}

	[Fact]
	public void Validate_AllowsStackedAbilityPoints_UpToCreationCap()
	{
		var data = LoadData();
		var boosts = new Dictionary<Ability, int>
		{
			[Ability.Strength] = 3,
			[Ability.Dexterity] = 1,
			[Ability.Constitution] = 1,
			[Ability.Charisma] = 1
		};

		Assert.Empty(Validate(data, abilityBoosts: boosts));
		var character = Create(data, abilityBoosts: boosts);
		Assert.Equal(16, character.AbilityScores[Ability.Strength]);
	}

	[Fact]
	public void Validate_TrainedSkillErrors_Reported()
	{
		var data = LoadData();

		var wrongCount = Validate(data, trainedSkills: new[] { Skill.Arcana });
		Assert.Contains(wrongCount, error => error.Contains("Expected 2 trained skill choice(s), got 1", StringComparison.Ordinal));

		var duplicate = Validate(data, trainedSkills: new[] { Skill.Arcana, Skill.Arcana });
		Assert.Contains(duplicate, error => error.Contains("Trained skill choices must be different", StringComparison.Ordinal));

		var notClassSkill = Validate(data, trainedSkills: new[] { Skill.Arcana, Skill.Athletics });
		Assert.Contains(notClassSkill, error => error.Contains("not a class skill for class 'wizard'", StringComparison.Ordinal));

		var fromBackground = Validate(data, trainedSkills: new[] { Skill.Religion, Skill.Arcana });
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

		var errors = Validate(
			testData,
			name: "Max",
			ancestryId: "test-ancestry",
			heritageId: "test-heritage",
			backgroundId: "warrior",
			classId: "fighter",
			keyAbility: Ability.Strength,
			abilityBoosts: new Dictionary<Ability, int>
			{
				[Ability.Strength] = 4,
				[Ability.Dexterity] = 1
			},
			trainedSkills: new[] { Skill.Acrobatics, Skill.Stealth, Skill.Survival });

		Assert.Contains(errors, error => error.Contains("exceeds 18", StringComparison.Ordinal));
	}

	[Fact]
	public void Create_InvalidRequest_ThrowsWithErrors()
	{
		var data = LoadData();

		var exception = Assert.Throws<CharacterValidationException>(() => Create(data, name: ""));

		Assert.NotEmpty(exception.Errors);
		Assert.Contains(exception.Errors, error => error.Contains("Name is required", StringComparison.Ordinal));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}

	private static Dictionary<Ability, int> DefaultBoosts()
	{
		return new Dictionary<Ability, int>
		{
			[Ability.Strength] = 2,
			[Ability.Dexterity] = 2,
			[Ability.Constitution] = 1,
			[Ability.Charisma] = 1
		};
	}

	private static IReadOnlyList<string> Validate(
		GameData data,
		string name = "Aria",
		string ancestryId = "human",
		string heritageId = "human-skilled",
		string backgroundId = "acolyte",
		string classId = "wizard",
		Ability keyAbility = Ability.Intelligence,
		IReadOnlyDictionary<Ability, int>? abilityBoosts = null,
		IReadOnlyList<Skill>? trainedSkills = null)
	{
		return CharacterBuilder.Validate(
			data,
			name,
			ancestryId,
			heritageId,
			backgroundId,
			classId,
			keyAbility,
			abilityBoosts ?? DefaultBoosts(),
			trainedSkills ?? new[] { Skill.Arcana, Skill.Crafting });
	}

	private static PathfinderCharacter Create(
		GameData data,
		string name = "Aria",
		string ancestryId = "human",
		string heritageId = "human-skilled",
		string backgroundId = "acolyte",
		string classId = "wizard",
		Ability keyAbility = Ability.Intelligence,
		IReadOnlyDictionary<Ability, int>? abilityBoosts = null,
		IReadOnlyList<Skill>? trainedSkills = null)
	{
		return CharacterBuilder.Create(
			data,
			name,
			ancestryId,
			heritageId,
			backgroundId,
			classId,
			keyAbility,
			abilityBoosts ?? DefaultBoosts(),
			trainedSkills ?? new[] { Skill.Arcana, Skill.Crafting });
	}
}
