using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class ProgressionTests
{
	[Fact]
	public void AwardExperience_LevelsUpAndGrantsPendingChoices()
	{
		var data = LoadData();
		var hero = CreateHero(data);

		var first = ProgressionRules.AwardExperience(hero, data.Progression, 120);

		Assert.Equal(1, first.OldLevel);
		Assert.Equal(2, first.NewLevel);
		Assert.Equal(1, first.AddedFeatChoices);
		Assert.Equal(1, first.AddedAbilityChoices);
		Assert.Equal(2, hero.Level);
		Assert.Equal(120, hero.ExperiencePoints);
		Assert.Equal(1, hero.PendingFeatChoices);
		Assert.Equal(1, hero.PendingAbilityChoices);

		var second = ProgressionRules.AwardExperience(hero, data.Progression, 200);

		Assert.Equal(2, second.OldLevel);
		Assert.Equal(3, second.NewLevel);
		Assert.Equal(0, second.AddedFeatChoices);
		Assert.Equal(1, second.AddedAbilityChoices);
		Assert.Equal(3, hero.Level);
		Assert.Equal(320, hero.ExperiencePoints);
		Assert.Equal(1, hero.PendingFeatChoices);
		Assert.Equal(2, hero.PendingAbilityChoices);
	}

	[Theory]
	[InlineData(0, 1)]
	[InlineData(99, 1)]
	[InlineData(100, 2)]
	[InlineData(299, 2)]
	[InlineData(300, 3)]
	[InlineData(600, 4)]
	[InlineData(1000, 5)]
	[InlineData(9999, 10)]
	public void GetLevelForExperience_UsesProgressionThresholds(int experience, int expectedLevel)
	{
		var data = LoadData();

		Assert.Equal(expectedLevel, ProgressionRules.GetLevelForExperience(data.Progression, experience));
	}

	[Fact]
	public void ChooseFeatAndAbility_ConsumePendingChoicesAndUpdateCombatant()
	{
		var data = LoadData();
		var hero = CreateHero(data);
		ProgressionRules.AwardExperience(hero, data.Progression, 120);
		var feat = data.Feats.First(candidate => !hero.Feats.Contains(candidate));
		var ability = data.Abilities.First(candidate => candidate.Kind != CombatAbilityKind.Consumable && !hero.Abilities.Contains(candidate));

		Assert.True(hero.TryChooseFeat(feat));
		Assert.Equal(0, hero.PendingFeatChoices);
		Assert.Contains(feat, hero.Feats);
		Assert.False(hero.TryChooseFeat(feat));
		Assert.True(hero.TryChooseAbility(ability));
		Assert.Equal(0, hero.PendingAbilityChoices);
		Assert.Contains(ability, hero.SelectedAbilities);
		Assert.Contains(ability, hero.Abilities);
		Assert.False(hero.CanChooseAbility(ability));

		var combatant = Combatant.FromCharacter(hero, CombatTeam.Party, 0, 0);
		Assert.Contains(ability, combatant.Abilities);
		Assert.Equal(hero.MaxHitPoints, combatant.MaxHitPoints);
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
