using PathfinderQuest.Data;
using PathfinderQuest.UI;

namespace PathfinderQuest.Tests.UI;

public sealed class MainMenuTests : IDisposable
{
	private readonly string _directory = Path.Combine(Path.GetTempPath(), "PathfinderQuestMainMenuTests", Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_directory))
			Directory.Delete(_directory, recursive: true);
	}

	[Fact]
	public void HasAnySaves_IsFalseWithoutSaveFilesAndTrueWithSave()
	{
		var store = new SaveStore(_directory);
		Assert.False(MainMenu.HasAnySaves(store));
		Assert.False(MainMenu.HasAnySaves(null));

		Directory.CreateDirectory(_directory);
		File.WriteAllText(Path.Combine(_directory, "My Hero.json"), "{}");
		Assert.True(MainMenu.HasAnySaves(store));
	}
}
