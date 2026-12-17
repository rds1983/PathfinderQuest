namespace PathfinderQuest.Model;

public sealed class PathfinderCharacter
{
	public required string Name { get; init; }
	public required AncestryDefinition Ancestry { get; init; }
	public required HeritageDefinition Heritage { get; init; }
	public required BackgroundDefinition Background { get; init; }
	public required ClassDefinition Class { get; init; }
	public required Ability KeyAbility { get; init; }
	public required AbilityScores AbilityScores { get; init; }
	public required int Level { get; init; }
	public required IReadOnlyDictionary<Skill, ProficiencyRank> SkillProficiencies { get; init; }
	public required IReadOnlyList<FeatDefinition> Feats { get; init; }

	public int MaxHitPoints
	{
		get
		{
			var perLevel = Class.HitPointsPerLevel + AbilityScores.GetModifier(Ability.Constitution);
			return Math.Max(1, Ancestry.HitPoints + perLevel * Level);
		}
	}

	public int ArmorClass => 10 + AbilityScores.GetModifier(Ability.Dexterity) + Proficiency.GetBonus(Class.DefenseRank, Level);

	public int Fortitude => AbilityScores.GetModifier(Ability.Constitution) + Proficiency.GetBonus(Class.Saves.Fortitude, Level);

	public int Reflex => AbilityScores.GetModifier(Ability.Dexterity) + Proficiency.GetBonus(Class.Saves.Reflex, Level);

	public int Will => AbilityScores.GetModifier(Ability.Wisdom) + Proficiency.GetBonus(Class.Saves.Will, Level);

	public int Perception => AbilityScores.GetModifier(Ability.Wisdom) + Proficiency.GetBonus(Class.PerceptionRank, Level);

	public ProficiencyRank GetSkillProficiency(Skill skill)
	{
		return SkillProficiencies.TryGetValue(skill, out var rank) ? rank : ProficiencyRank.Untrained;
	}

	public int GetSkillBonus(Skill skill)
	{
		var abilityModifier = AbilityScores.GetModifier(SkillAbilities.GetAbility(skill));
		var proficiencyBonus = Proficiency.GetBonus(GetSkillProficiency(skill), Level);
		return abilityModifier + proficiencyBonus;
	}
}
