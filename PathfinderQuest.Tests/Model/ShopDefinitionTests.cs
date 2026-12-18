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
			Wares = new[] { new ItemDefinition { Id = "" } }
		};

		var ex = Assert.Throws<InvalidDataException>(() => shop.EnsureValid());
		Assert.Contains("id", ex.Message);
		Assert.Contains("name", ex.Message);
		Assert.Contains("greeting", ex.Message);
		Assert.Contains("empty item id", ex.Message);
	}

	[Fact]
	public void EnsureValid_AcceptsValidShop()
	{
		var shop = new ShopDefinition
		{
			Id = "goods",
			Name = "Goods",
			Greeting = "Welcome!",
			Wares = new[] { new ItemDefinition { Id = "hemp-rope" } }
		};

		shop.EnsureValid();
	}
}
