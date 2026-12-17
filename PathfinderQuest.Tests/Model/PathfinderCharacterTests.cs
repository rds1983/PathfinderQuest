using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class PathfinderCharacterTests
{
	[Fact]
	public void LevelOneCharacter_ComputesHpAcSavesPerceptionAndSkills()
	{
		var data = LoadData();
		var character = CreateCharacter(data, level: 1);

		// Human 8 HP + (Wizard 6 + Con +1) * 1 level
		Assert.Equal(15, character.MaxHitPoints);
		// 10 + Dex +1 + untrained defense bonus 0
		Assert.Equal(11, character.ArmorClass);
		// Wizard saves: Fort trained, Reflex trained, Will expert
		Assert.Equal(4, character.Fortitude);
		Assert.Equal(4, character.Reflex);
		Assert.Equal(5, character.Will);
		// Wizard perception trained
		Assert.Equal(3, character.Perception);

		Assert.Equal("Aria", character.Name);
		Assert.Equal("human", character.Ancestry.Id);
		Assert.Equal("human-skilled", character.Heritage.Id);
		Assert.Equal("acolyte", character.Background.Id);
		Assert.Equal("wizard", character.Class.Id);
		Assert.Equal(Ability.Intelligence, character.KeyAbility);
		Assert.Equal(ProficiencyRank.Trained, character.GetSkillProficiency(Skill.Religion));
		Assert.Equal(ProficiencyRank.Expert, character.GetSkillProficiency(Skill.Arcana));
		Assert.Equal(ProficiencyRank.Untrained, character.GetSkillProficiency(Skill.Athletics));

		// Religion: Wis 0 + trained (1 + 2)
		Assert.Equal(3, character.GetSkillBonus(Skill.Religion));
		// Arcana: Int +2 + expert (1 + 4)
		Assert.Equal(7, character.GetSkillBonus(Skill.Arcana));
		// Untrained Acrobatics: Dex +1 + 0
		Assert.Equal(1, character.GetSkillBonus(Skill.Acrobatics));
		Assert.Single(character.Feats);
		Assert.Equal("student-of-the-canon", character.Feats[0].Id);
	}

	[Fact]
	public void HigherLevelCharacter_ScalesLevelBasedValues()
	{
		var data = LoadData();
		var character = CreateCharacter(data, level: 3);

		// Human 8 + (Wizard 6 + Con 1) * 3 = 29
		Assert.Equal(29, character.MaxHitPoints);
		// Untrained defense does not add level
		Assert.Equal(11, character.ArmorClass);
		// Fort: Con 1 + trained (3 + 2) = 6
		Assert.Equal(6, character.Fortitude);
		Assert.Equal(6, character.Reflex);
		// Will: Wis 0 + expert (3 + 4) = 7
		Assert.Equal(7, character.Will);
		// Perception: Wis 0 + trained (3 + 2) = 5
		Assert.Equal(5, character.Perception);
		// Arcana: Int 2 + expert (3 + 4) = 9
		Assert.Equal(9, character.GetSkillBonus(Skill.Arcana));
		// Untrained skill does not add level
		Assert.Equal(1, character.GetSkillBonus(Skill.Acrobatics));
	}

	[Fact]
	public void MaxHitPoints_IsClampedToOne()
	{
		var data = LoadData();
		var baseCharacter = CreateCharacter(data, level: 1);
		var scores = new AbilityScores();
		for (var i = 0; i < 14; i++)
			scores.Flaw(Ability.Constitution); // Con -18 => modifier -14

		var character = new PathfinderCharacter
		{
			Name = baseCharacter.Name,
			Ancestry = baseCharacter.Ancestry,
			Heritage = baseCharacter.Heritage,
			Background = baseCharacter.Background,
			Class = baseCharacter.Class,
			KeyAbility = baseCharacter.KeyAbility,
			AbilityScores = scores,
			Level = 1,
			SkillProficiencies = baseCharacter.SkillProficiencies,
			Feats = baseCharacter.Feats
		};

		Assert.Equal(1, character.MaxHitPoints);
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}

	private static PathfinderCharacter CreateCharacter(GameData data, int level)
	{
		var scores = new AbilityScores();
		scores.Boost(Ability.Strength);       // 12 (+1)
		scores.Boost(Ability.Dexterity);      // 12 (+1)
		scores.Boost(Ability.Constitution);   // 12 (+1)
		scores.Boost(Ability.Intelligence);   // 12 (+1)
		scores.Boost(Ability.Intelligence);   // 14 (+2)

		return new PathfinderCharacter
		{
			Name = "Aria",
			Ancestry = data.Ancestries.Single(a => a.Id == "human"),
			Heritage = data.Heritages.Single(h => h.Id == "human-skilled"),
			Background = data.Backgrounds.Single(b => b.Id == "acolyte"),
			Class = data.Classes.Single(c => c.Id == "wizard"),
			KeyAbility = Ability.Intelligence,
			AbilityScores = scores,
			Level = level,
			SkillProficiencies = new Dictionary<Skill, ProficiencyRank>
			{
				[Skill.Religion] = ProficiencyRank.Trained,
				[Skill.Arcana] = ProficiencyRank.Expert
			},
			Feats = new[] { data.Feats.Single(f => f.Id == "student-of-the-canon") }
		};
	}
}
