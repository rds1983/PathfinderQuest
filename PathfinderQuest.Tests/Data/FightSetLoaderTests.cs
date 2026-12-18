using PathfinderQuest.Data;

namespace PathfinderQuest.Tests.Data;

public sealed class FightSetLoaderTests
{
	[Theory]
	[InlineData("goblins.json", "fight-goblins", "Goblin Warrior", 3)]
	[InlineData("wolves.json", "fight-wolves", "Wolf", 2)]
	[InlineData("undead.json", "fight-undead", "Skeleton Warrior", 2)]
	[InlineData("dragons.json", "fight-dragons", "Young Red Dragon", 1)]
	public void Load_ShippedFightSets_LoadsAndValidates(string fileName, string expectedId, string enemyName, int enemyCount)
	{
		var loader = LoadLoader();

		var fight = FightSetLoader.Load(loader, fileName);

		Assert.Equal(expectedId, fight.Id);
		Assert.Contains(fight.Enemies, enemy => enemy.Name == enemyName && enemy.Count == enemyCount);
	}

	[Theory]
	[InlineData("dragons.json", "dragons.json")]
	[InlineData("Fights\\dragons.json", "dragons.json")]
	[InlineData("dragons", "dragons.json")]
	public void NormalizeFileName_AcceptsPlainOrPrefixedNames(string input, string expected)
	{
		Assert.Equal(expected, FightSetLoader.NormalizeFileName(input));
	}

	[Fact]
	public void Load_RejectsPathTraversal()
	{
		var loader = LoadLoader();

		Assert.Throws<ArgumentException>(() => FightSetLoader.Load(loader, "../Config/game.json"));
	}

	[Fact]
	public void Load_MissingFightFile_Throws()
	{
		var loader = LoadLoader();

		Assert.Throws<FileNotFoundException>(() => FightSetLoader.Load(loader, "does-not-exist.json"));
	}

	private static JsonDataLoader LoadLoader()
	{
		return new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
	}
}
