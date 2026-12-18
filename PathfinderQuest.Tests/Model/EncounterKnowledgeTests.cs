using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class EncounterKnowledgeTests
{
	private static EncounterDefinition CreateWolves()
	{
		return new EncounterDefinition
		{
			Id = "wilds-wolves",
			Name = "Hungry Wolves",
			Description = "Wolves circle.",
			Danger = DangerLevel.Moderate,
			LoreSkill = Skill.Nature,
			Enemies = new[]
			{
				new EncounterEnemy { Name = "Wolf", Count = 2 },
				new EncounterEnemy { Name = "Dire Wolf", Count = 1 }
			}
		};
	}

	[Fact]
	public void Describe_HighLoreBonus_ShowsAccurateListAndDanger()
	{
		var knowledge = EncounterKnowledge.Describe(CreateWolves(), EncounterKnowledge.AccurateThreshold);

		Assert.Equal("2x Wolf, Dire Wolf", knowledge.Enemies);
		Assert.Equal("Moderate", knowledge.Danger);
		Assert.Equal(EnemyKnowledgeLevel.Accurate, knowledge.Level);
	}

	[Fact]
	public void Describe_MediumLoreBonus_ShowsNamesWithoutCounts()
	{
		var knowledge = EncounterKnowledge.Describe(CreateWolves(), EncounterKnowledge.PartialThreshold);

		Assert.Equal("Wolf, Dire Wolf", knowledge.Enemies);
		Assert.Equal("Moderate", knowledge.Danger);
		Assert.Equal(EnemyKnowledgeLevel.Partial, knowledge.Level);
	}

	[Fact]
	public void Describe_LowLoreBonus_ShowsRoughEstimate()
	{
		var knowledge = EncounterKnowledge.Describe(CreateWolves(), 0);

		Assert.Equal("Unknown creatures (about 3 enemies)", knowledge.Enemies);
		Assert.Equal("Moderate", knowledge.Danger);
		Assert.Equal(EnemyKnowledgeLevel.Rough, knowledge.Level);
	}

	[Fact]
	public void FormatTooltip_IncludesSkillAndKnowledgeQuality()
	{
		var rough = EncounterKnowledge.FormatTooltip(CreateWolves(), 2);
		Assert.Contains("Hungry Wolves", rough);
		Assert.Contains("Unknown creatures (about 3 enemies)", rough);
		Assert.Contains("Danger: Moderate (estimated)", rough);
		Assert.Contains("Nature +2 (rough estimate)", rough);

		var accurate = EncounterKnowledge.FormatTooltip(CreateWolves(), 6);
		Assert.Contains("2x Wolf, Dire Wolf", accurate);
		Assert.Contains("Danger: Moderate", accurate);
		Assert.Contains("Nature +6 (accurate knowledge)", accurate);
	}
}
