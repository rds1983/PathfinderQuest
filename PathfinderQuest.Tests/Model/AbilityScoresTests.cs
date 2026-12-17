using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class AbilityScoresTests
{
	[Fact]
	public void NewCharacter_HasTenInEveryAbility()
	{
		var scores = new AbilityScores();

		foreach (var ability in Enum.GetValues<Ability>())
		{
			Assert.Equal(10, scores[ability]);
			Assert.Equal(0, scores.GetModifier(ability));
		}
	}

	[Fact]
	public void Boost_RaisesScoreByTwo_AndModifierAppropriately()
	{
		var scores = new AbilityScores();

		scores.Boost(Ability.Strength);
		scores.Boost(Ability.Strength);

		Assert.Equal(14, scores[Ability.Strength]);
		Assert.Equal(2, scores.GetModifier(Ability.Strength));
	}

	[Fact]
	public void Flaw_LowersScoreByTwo_AndModifierAppropriately()
	{
		var scores = new AbilityScores();

		scores.Flaw(Ability.Charisma);

		Assert.Equal(8, scores[Ability.Charisma]);
		Assert.Equal(-1, scores.GetModifier(Ability.Charisma));
	}

	[Theory]
	[InlineData(1, -5)]
	[InlineData(7, -2)]
	[InlineData(8, -1)]
	[InlineData(9, -1)]
	[InlineData(10, 0)]
	[InlineData(11, 0)]
	[InlineData(12, 1)]
	[InlineData(14, 2)]
	[InlineData(18, 4)]
	[InlineData(20, 5)]
	public void GetModifier_ComputesPathfinderModifier(int score, int expected)
	{
		Assert.Equal(expected, AbilityScores.GetModifier(score));
	}

	[Fact]
	public void InvalidAbility_Throws()
	{
		var scores = new AbilityScores();

		Assert.Throws<ArgumentOutOfRangeException>(() => scores.Boost((Ability)99));
		Assert.Throws<ArgumentOutOfRangeException>(() => scores.Flaw((Ability)99));
		Assert.Throws<ArgumentOutOfRangeException>(() => scores.GetModifier((Ability)99));
	}
}
