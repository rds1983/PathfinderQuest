using PathfinderQuest;

namespace PathfinderQuest.Tests;

public sealed class GameLaunchOptionsTests
{
	[Fact]
	public void Parse_NoArguments_HasNoSaveName()
	{
		var options = GameLaunchOptions.Parse(Array.Empty<string>());

		Assert.Equal(string.Empty, options.SaveName);
		Assert.False(options.OpenParty);
	}

	[Fact]
	public void Parse_PartyFlag_SetsOpenParty()
	{
		var options = GameLaunchOptions.Parse(new[] { "--save", "My Hero", "--party" });

		Assert.Equal("My Hero", options.SaveName);
		Assert.True(options.OpenParty);
	}

	[Theory]
	[InlineData("--save", "My Hero", "--encounter", "wilds-wolves")]
	[InlineData("--save=My Hero", "--encounter=wilds-wolves")]
	public void Parse_EncounterArguments_SetEncounterId(params string[] args)
	{
		var options = GameLaunchOptions.Parse(args);

		Assert.Equal("My Hero", options.SaveName);
		Assert.Equal("wilds-wolves", options.EncounterId);
	}

	[Theory]
	[InlineData("--save", "My Hero", "My Hero")]
	[InlineData("--save", "  Trimmed Save  ", "Trimmed Save")]
	public void Parse_SaveArguments_SetSaveName(string first, string second, string expected)
	{
		var options = GameLaunchOptions.Parse(new[] { first, second });

		Assert.Equal(expected, options.SaveName);
	}

	[Fact]
	public void Parse_EqualsSyntax_SetsSaveName()
	{
		var options = GameLaunchOptions.Parse(new[] { "--save=Chapter One" });

		Assert.Equal("Chapter One", options.SaveName);
	}

	[Theory]
	[InlineData("--save", "rds", "--fightWith", "dragons.json")]
	[InlineData("--save=rds", "--fightWith=dragons.json")]
	public void Parse_FightWithArguments_SetSaveNameAndFightFile(params string[] args)
	{
		var options = GameLaunchOptions.Parse(args);

		Assert.Equal("rds", options.SaveName);
		Assert.Equal("dragons.json", options.FightWith);
	}

	[Theory]
	[InlineData("--restart", "My Hero", "My Hero")]
	[InlineData("--restart", "  Trimmed Save  ", "Trimmed Save")]
	public void Parse_RestartArguments_SetRestartSaveName(string first, string second, string expected)
	{
		var options = GameLaunchOptions.Parse(new[] { first, second });

		Assert.Equal(expected, options.RestartSaveName);
		Assert.Equal(string.Empty, options.SaveName);
	}

	[Fact]
	public void Parse_RestartEqualsSyntax_SetsRestartSaveName()
	{
		var options = GameLaunchOptions.Parse(new[] { "--restart=My Hero" });

		Assert.Equal("My Hero", options.RestartSaveName);
		Assert.Equal(string.Empty, options.SaveName);
	}

	[Theory]
	[InlineData("--restart")]
	[InlineData("--restart", "   ")]
	[InlineData("--restart=bad/name")]
	public void Parse_InvalidRestartArguments_LeaveRestartSaveNameUnset(params string[] args)
	{
		var options = GameLaunchOptions.Parse(args);

		Assert.Equal(string.Empty, options.RestartSaveName);
	}

	[Theory]
	[InlineData("--save")]
	[InlineData("--save", "   ")]
	[InlineData("--save=bad/name")]
	[InlineData("--unknown", "5")]
	public void Parse_InvalidOrUnknownArguments_LeaveSaveNameUnset(params string[] args)
	{
		var options = GameLaunchOptions.Parse(args);

		Assert.Equal(string.Empty, options.SaveName);
		Assert.Equal(string.Empty, options.RestartSaveName);
	}

	[Fact]
	public void Parse_RejectsNullArguments()
	{
		var options = GameLaunchOptions.Parse(null);

		Assert.Equal(string.Empty, options.SaveName);
		Assert.Equal(string.Empty, options.RestartSaveName);
	}
}
