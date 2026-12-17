using PathfinderQuest.Data;

namespace PathfinderQuest.Tests.Data;

public sealed class GameDataLoaderTests
{
	[Fact]
	public void Load_ShippedData_LoadsSettingsAndValidatedMaps()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));

		var data = GameDataLoader.Load(loader);

		Assert.Equal("Pathfinder Quest", data.Settings.Title);
		Assert.Equal(4, data.Settings.MaxPartySize);
		var town = Assert.Single(data.Maps);
		Assert.Equal("first-town", town.Id);
	}

	[Fact]
	public void Load_NoConfigCategory_Throws()
	{
		var root = Path.Combine(Path.GetTempPath(), "PathfinderQuestTests", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		try
		{
			var loader = new JsonDataLoader(root);

			Assert.Throws<DirectoryNotFoundException>(() => GameDataLoader.Load(loader));
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}
}
