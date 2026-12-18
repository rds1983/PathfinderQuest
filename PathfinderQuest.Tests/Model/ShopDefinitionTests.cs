using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class ShopDefinitionTests
{
	[Fact]
	public void EnsureValid_RejectsMalformedShop()
	{
		var shop = new ShopDefinition
		{
			Id = "",
			Name = "",
			Greeting = "",
			Wares = new[] { new ShopItem { Name = "", Description = "", Price = -1 } }
		};

		var ex = Assert.Throws<InvalidDataException>(() => shop.EnsureValid());
		Assert.Contains("id", ex.Message);
		Assert.Contains("name", ex.Message);
		Assert.Contains("greeting", ex.Message);
		Assert.Contains("empty name", ex.Message);
		Assert.Contains("empty description", ex.Message);
		Assert.Contains("negative price", ex.Message);
	}

	[Fact]
	public void EnsureValid_AcceptsValidShop()
	{
		var shop = new ShopDefinition
		{
			Id = "goods",
			Name = "Goods",
			Greeting = "Welcome!",
			Wares = new[] { new ShopItem { Name = "Rope", Description = "Sturdy rope.", Price = 10 } }
		};

		shop.EnsureValid();
	}
}
