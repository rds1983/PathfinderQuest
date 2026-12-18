using PathfinderQuest;

namespace PathfinderQuest.Tests;

public sealed class GameLaunchOptionsTests
{
	[Fact]
	public void Parse_NoArguments_HasNoSlot()
	{
		var options = GameLaunchOptions.Parse(Array.Empty<string>());

		Assert.Equal(0, options.SlotIndex);
		Assert.False(options.OpenParty);
	}

	[Fact]
	public void Parse_PartyFlag_SetsOpenParty()
	{
		var options = GameLaunchOptions.Parse(new[] { "--slot", "3", "--party" });

		Assert.Equal(3, options.SlotIndex);
		Assert.True(options.OpenParty);
	}

	[Theory]
	[InlineData("--slot", "3", "--encounter", "wilds-wolves")]
	[InlineData("--slot", "3", "--encounter=wilds-wolves")]
	public void Parse_EncounterArguments_SetEncounterId(params string[] args)
	{
		var options = GameLaunchOptions.Parse(args);

		Assert.Equal(3, options.SlotIndex);
		Assert.Equal("wilds-wolves", options.EncounterId);
	}

	[Theory]
	[InlineData("--slot", "3", 3)]
	[InlineData("--slot", "10", 10)]
	[InlineData("--slot", "1", 1)]
	public void Parse_ValidSlotArguments_SetsSlotIndex(string first, string second, int expected)
	{
		var options = GameLaunchOptions.Parse(new[] { first, second });

		Assert.Equal(expected, options.SlotIndex);
	}

	[Fact]
	public void Parse_EqualsSyntax_SetsSlotIndex()
	{
		var options = GameLaunchOptions.Parse(new[] { "--slot=7" });

		Assert.Equal(7, options.SlotIndex);
	}

	[Theory]
	[InlineData("--slot")]
	[InlineData("--slot", "0")]
	[InlineData("--slot", "11")]
	[InlineData("--slot", "abc")]
	[InlineData("--slot=-1")]
	[InlineData("--unknown", "5")]
	public void Parse_InvalidOrUnknownArguments_LeaveSlotUnset(params string[] args)
	{
		var options = GameLaunchOptions.Parse(args);

		Assert.Equal(0, options.SlotIndex);
	}

	[Fact]
	public void Parse_RejectsNullArguments()
	{
		var options = GameLaunchOptions.Parse(null);

		Assert.Equal(0, options.SlotIndex);
	}
}
