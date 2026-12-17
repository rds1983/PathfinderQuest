using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class ProficiencyTests
{
	[Theory]
	[InlineData(ProficiencyRank.Untrained, 0, 0)]
	[InlineData(ProficiencyRank.Untrained, 1, 0)]
	[InlineData(ProficiencyRank.Untrained, 10, 0)]
	[InlineData(ProficiencyRank.Trained, 1, 3)]
	[InlineData(ProficiencyRank.Expert, 1, 5)]
	[InlineData(ProficiencyRank.Master, 1, 7)]
	[InlineData(ProficiencyRank.Legendary, 1, 9)]
	[InlineData(ProficiencyRank.Trained, 5, 7)]
	[InlineData(ProficiencyRank.Expert, 10, 14)]
	[InlineData(ProficiencyRank.Master, 15, 21)]
	[InlineData(ProficiencyRank.Legendary, 20, 28)]
	public void GetBonus_AddsRankAndLevel_ExceptUntrained(ProficiencyRank rank, int level, int expected)
	{
		Assert.Equal(expected, Proficiency.GetBonus(rank, level));
	}

	[Fact]
	public void GetBonus_RejectsNegativeLevelAndInvalidRank()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => Proficiency.GetBonus(ProficiencyRank.Trained, -1));
		Assert.Throws<ArgumentOutOfRangeException>(() => Proficiency.GetBonus((ProficiencyRank)99, 1));
	}

	[Theory]
	[InlineData(Skill.Acrobatics, Ability.Dexterity)]
	[InlineData(Skill.Arcana, Ability.Intelligence)]
	[InlineData(Skill.Athletics, Ability.Strength)]
	[InlineData(Skill.Crafting, Ability.Intelligence)]
	[InlineData(Skill.Deception, Ability.Charisma)]
	[InlineData(Skill.Diplomacy, Ability.Charisma)]
	[InlineData(Skill.Intimidation, Ability.Charisma)]
	[InlineData(Skill.Lore, Ability.Intelligence)]
	[InlineData(Skill.Medicine, Ability.Wisdom)]
	[InlineData(Skill.Nature, Ability.Wisdom)]
	[InlineData(Skill.Occultism, Ability.Intelligence)]
	[InlineData(Skill.Performance, Ability.Charisma)]
	[InlineData(Skill.Religion, Ability.Wisdom)]
	[InlineData(Skill.Society, Ability.Intelligence)]
	[InlineData(Skill.Stealth, Ability.Dexterity)]
	[InlineData(Skill.Survival, Ability.Wisdom)]
	[InlineData(Skill.Thievery, Ability.Dexterity)]
	public void SkillAbilities_MapsEverySkillToKeyAbility(Skill skill, Ability expectedAbility)
	{
		Assert.Equal(expectedAbility, SkillAbilities.GetAbility(skill));
	}

	[Fact]
	public void SkillAbilities_InvalidSkill_Throws()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => SkillAbilities.GetAbility((Skill)99));
	}
}
