using PathfinderQuest.Data;
using PathfinderQuest.Model;
using PathfinderQuest.UI;

namespace PathfinderQuest.Tests.UI;

public sealed class CharacterCreationStateTests
{
	[Fact]
	public void Constructor_SelectsDefaultsAndReportsMissingNameAbilityPointsAndSkills()
	{
		var data = LoadData();

		var state = new CharacterCreationState(data);

		Assert.Equal(data.Ancestries[0], state.Ancestry);
		Assert.Equal(state.AvailableHeritages[0], state.Heritage);
		Assert.Equal(data.Backgrounds[0], state.Background);
		Assert.Equal(data.Classes[0], state.Class);
		Assert.Equal(state.Class.KeyAbilities[0], state.KeyAbility);
		Assert.Empty(state.AbilityBoosts);
		Assert.Empty(state.TrainedSkills);
		Assert.Equal(state.Ancestry.FreeAbilityBoosts, state.FreeAncestryBoostPoints);
		Assert.Equal(state.Ancestry.FreeAbilityBoosts + CharacterBuilder.FreeAbilityBoostCount, state.TotalAbilityBoostPoints);
		Assert.Equal(state.TotalAbilityBoostPoints, state.RemainingAbilityBoostPoints);

		var errors = state.Validate();
		Assert.Contains(errors, error => error.Contains("Name is required", StringComparison.Ordinal));
		Assert.Contains(errors, error => error.Contains("ability point", StringComparison.OrdinalIgnoreCase));
		Assert.Contains(errors, error => error.Contains("trained skill", StringComparison.Ordinal));
	}

	[Fact]
	public void ValidState_BuildsCharacterAndPreviewMatches()
	{
		var data = LoadData();
		var state = CreateValidState(data);

		Assert.Empty(state.Validate());
		Assert.Equal(0, state.RemainingAbilityBoostPoints);
		var preview = state.PreviewAbilityScores();
		var character = state.CreateCharacter();

		Assert.Equal("Aria", character.Name);
		Assert.Equal(14, character.AbilityScores[Ability.Strength]);
		Assert.Equal(14, character.AbilityScores[Ability.Dexterity]);
		Assert.Equal(12, character.AbilityScores[Ability.Constitution]);
		Assert.Equal(16, character.AbilityScores[Ability.Intelligence]);
		Assert.Equal(12, character.AbilityScores[Ability.Wisdom]);
		Assert.Equal(10, character.AbilityScores[Ability.Charisma]);
		foreach (var ability in Enum.GetValues<Ability>())
			Assert.Equal(character.AbilityScores[ability], preview[ability]);

		Assert.Equal(15, character.MaxHitPoints);
		Assert.Equal(12, character.ArmorClass);
		Assert.Equal(4, character.Fortitude);
		Assert.Equal(5, character.Reflex);
		Assert.Equal(6, character.Will);
		Assert.Equal(4, character.Perception);
		Assert.Equal(character.MaxHitPoints, state.PreviewMaxHitPoints);
		Assert.Equal(character.ArmorClass, state.PreviewArmorClass);
		Assert.Equal(character.Fortitude, state.PreviewFortitude);
		Assert.Equal(character.Reflex, state.PreviewReflex);
		Assert.Equal(character.Will, state.PreviewWill);
		Assert.Equal(character.Perception, state.PreviewPerception);
		Assert.Equal(6, character.GetSkillBonus(Skill.Arcana));
		Assert.Equal(6, character.GetSkillBonus(Skill.Crafting));
		Assert.Equal(4, character.GetSkillBonus(Skill.Religion));
		Assert.Equal(2, character.GetSkillBonus(Skill.Athletics));
		Assert.Single(character.Feats);
		Assert.Equal("student-of-the-canon", character.Feats[0].Id);
	}

	[Fact]
	public void SelectAncestry_ResetsHeritageAndAbilityPoints()
	{
		var data = LoadData();
		var state = new CharacterCreationState(data);
		var human = data.Ancestries.Single(a => a.Id == "human");

		state.SelectAncestry(human);
		Assert.All(state.AvailableHeritages, heritage => Assert.Equal(human.Id, heritage.AncestryId));
		Assert.Equal("human-skilled", state.Heritage.Id);
		Assert.Equal(2, state.FreeAncestryBoostPoints);
		Assert.Equal(2 + CharacterBuilder.FreeAbilityBoostCount, state.TotalAbilityBoostPoints);
		Assert.Equal(state.TotalAbilityBoostPoints, state.RemainingAbilityBoostPoints);

		state.AddAbilityBoost(Ability.Strength);
		state.AddAbilityBoost(Ability.Dexterity);
		Assert.Equal(2, state.AbilityBoosts.Count);

		var dwarf = data.Ancestries.Single(a => a.Id == "dwarf");
		state.SelectAncestry(dwarf);
		Assert.Equal("dwarf-forge", state.Heritage.Id);
		Assert.Empty(state.AbilityBoosts);
		Assert.Equal(0, state.FreeAncestryBoostPoints);
		Assert.Equal(CharacterBuilder.FreeAbilityBoostCount, state.TotalAbilityBoostPoints);
		Assert.Equal(CharacterBuilder.FreeAbilityBoostCount, state.RemainingAbilityBoostPoints);
	}

	[Fact]
	public void SelectHeritage_RejectsHeritageOfAnotherAncestry()
	{
		var data = LoadData();
		var state = new CharacterCreationState(data);
		var elfHeritage = data.Heritages.Single(h => h.Id == "elf-ancient");

		Assert.Throws<ArgumentException>(() => state.SelectHeritage(elfHeritage));
	}

	[Fact]
	public void SelectClass_ResetsKeyAbilityAndTrainedSkills()
	{
		var data = LoadData();
		var state = new CharacterCreationState(data);
		state.SetTrainedSkill(Skill.Diplomacy, true);

		state.SelectClass(data.Classes.Single(c => c.Id == "wizard"));

		Assert.Equal("wizard", state.Class.Id);
		Assert.Equal(Ability.Intelligence, state.KeyAbility);
		Assert.Empty(state.TrainedSkills);
	}

	[Fact]
	public void SelectKeyAbility_RejectsInvalidAbilityForClass()
	{
		var data = LoadData();
		var state = new CharacterCreationState(data);
		state.SelectClass(data.Classes.Single(c => c.Id == "wizard"));

		Assert.Throws<ArgumentOutOfRangeException>(() => state.SelectKeyAbility(Ability.Strength));
	}

	[Fact]
	public void AbilityPointAllocation_UpdatesRequestAndEnforcesLimits()
	{
		var data = LoadData();
		var state = CreateValidState(data);

		Assert.Equal(0, state.RemainingAbilityBoostPoints);
		Assert.Equal(2, state.GetAbilityBoostCount(Ability.Strength));
		Assert.True(state.CanRemoveAbilityBoost(Ability.Strength));
		Assert.False(state.CanAddAbilityBoost(Ability.Strength));
		Assert.False(state.CanRemoveAbilityBoost(Ability.Wisdom));
		Assert.Throws<InvalidOperationException>(() => state.AddAbilityBoost(Ability.Strength));
		Assert.Throws<InvalidOperationException>(() => state.RemoveAbilityBoost(Ability.Wisdom));

		state.RemoveAbilityBoost(Ability.Strength);
		Assert.Equal(1, state.RemainingAbilityBoostPoints);
		Assert.True(state.CanAddAbilityBoost(Ability.Strength));
		state.AddAbilityBoost(Ability.Strength);

		var request = state.BuildRequest();
		Assert.Equal(6, request.AbilityBoosts.Values.Sum());
		Assert.Equal(2, request.AbilityBoosts[Ability.Strength]);
		Assert.False(request.AbilityBoosts.ContainsKey(Ability.Wisdom));

		Assert.Throws<ArgumentOutOfRangeException>(() => state.AddAbilityBoost((Ability)99));
		Assert.Throws<ArgumentOutOfRangeException>(() => state.RemoveAbilityBoost((Ability)99));
		Assert.Throws<ArgumentOutOfRangeException>(() => state.GetAbilityBoostCount((Ability)99));
	}

	[Fact]
	public void AbilityPointAllocation_CannotExceedCreationCap()
	{
		var data = LoadData();
		var state = new CharacterCreationState(data)
		{
			Name = "Cap"
		};
		state.SelectAncestry(data.Ancestries.Single(a => a.Id == "human"));
		state.SelectBackground(data.Backgrounds.Single(b => b.Id == "acolyte"));
		state.SelectClass(data.Classes.Single(c => c.Id == "wizard"));
		state.SelectKeyAbility(Ability.Intelligence);

		// Int starts at 14 (background +2, class key +2).
		state.AddAbilityBoost(Ability.Intelligence);
		state.AddAbilityBoost(Ability.Intelligence);

		Assert.Equal(18, state.PreviewAbilityScores()[Ability.Intelligence]);
		Assert.Equal(4, state.RemainingAbilityBoostPoints);
		Assert.False(state.CanAddAbilityBoost(Ability.Intelligence));
		Assert.Throws<InvalidOperationException>(() => state.AddAbilityBoost(Ability.Intelligence));
		Assert.True(state.CanAddAbilityBoost(Ability.Strength));
	}

	[Fact]
	public void SetTrainedSkill_TogglesAndValidates()
	{
		var data = LoadData();
		var state = CreateValidState(data);

		Assert.True(state.IsTrainedSkillSelected(Skill.Arcana));
		state.SetTrainedSkill(Skill.Arcana, false);
		Assert.False(state.IsTrainedSkillSelected(Skill.Arcana));
		Assert.DoesNotContain(Skill.Arcana, state.BuildRequest().TrainedSkills);

		Assert.Throws<ArgumentOutOfRangeException>(() => state.SetTrainedSkill((Skill)99, true));
	}

	[Fact]
	public void Validate_ReflectsInvalidSelections()
	{
		var data = LoadData();
		var state = new CharacterCreationState(data)
		{
			Name = "Aria"
		};
		state.SelectAncestry(data.Ancestries.Single(a => a.Id == "human"));
		state.SelectBackground(data.Backgrounds.Single(b => b.Id == "acolyte"));
		state.SelectClass(data.Classes.Single(c => c.Id == "wizard"));
		state.SelectKeyAbility(Ability.Intelligence);
		state.SetTrainedSkill(Skill.Arcana, true);
		state.SetTrainedSkill(Skill.Crafting, true);
		state.AddAbilityBoost(Ability.Strength);
		state.AddAbilityBoost(Ability.Dexterity);

		var errors = state.Validate();

		Assert.Contains(errors, error => error.Contains("Expected 6 ability point(s), got 2", StringComparison.Ordinal));
	}

	[Fact]
	public void CreateCharacter_TrimsName_AndInvalidStateThrows()
	{
		var data = LoadData();
		var state = CreateValidState(data);
		state.Name = "  Aria  ";

		var character = state.CreateCharacter();
		Assert.Equal("Aria", character.Name);

		state.Name = "";
		var exception = Assert.Throws<CharacterValidationException>(() => state.CreateCharacter());
		Assert.Contains(exception.Errors, error => error.Contains("Name is required", StringComparison.Ordinal));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}

	private static CharacterCreationState CreateValidState(GameData data)
	{
		var state = new CharacterCreationState(data)
		{
			Name = "Aria"
		};
		state.SelectAncestry(data.Ancestries.Single(a => a.Id == "human"));
		state.SelectHeritage(data.Heritages.Single(h => h.Id == "human-skilled"));
		state.SelectBackground(data.Backgrounds.Single(b => b.Id == "acolyte"));
		state.SelectClass(data.Classes.Single(c => c.Id == "wizard"));
		state.SelectKeyAbility(Ability.Intelligence);
		state.AddAbilityBoost(Ability.Strength);
		state.AddAbilityBoost(Ability.Strength);
		state.AddAbilityBoost(Ability.Dexterity);
		state.AddAbilityBoost(Ability.Dexterity);
		state.AddAbilityBoost(Ability.Constitution);
		state.AddAbilityBoost(Ability.Intelligence);
		state.SetTrainedSkill(Skill.Arcana, true);
		state.SetTrainedSkill(Skill.Crafting, true);
		return state;
	}
}
