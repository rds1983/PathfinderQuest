namespace PathfinderQuest.Model;

public static class SkillAbilities
{
	public static Ability GetAbility(Skill skill)
	{
		return skill switch
		{
			Skill.Acrobatics => Ability.Dexterity,
			Skill.Arcana => Ability.Intelligence,
			Skill.Athletics => Ability.Strength,
			Skill.Crafting => Ability.Intelligence,
			Skill.Deception => Ability.Charisma,
			Skill.Diplomacy => Ability.Charisma,
			Skill.Intimidation => Ability.Charisma,
			Skill.Lore => Ability.Intelligence,
			Skill.Medicine => Ability.Wisdom,
			Skill.Nature => Ability.Wisdom,
			Skill.Occultism => Ability.Intelligence,
			Skill.Performance => Ability.Charisma,
			Skill.Religion => Ability.Wisdom,
			Skill.Society => Ability.Intelligence,
			Skill.Stealth => Ability.Dexterity,
			Skill.Survival => Ability.Wisdom,
			Skill.Thievery => Ability.Dexterity,
			_ => throw new ArgumentOutOfRangeException(nameof(skill))
		};
	}
}
