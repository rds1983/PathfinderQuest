using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class DialogueTests
{
	[Fact]
	public void EnsureValid_RejectsMissingLinesAndEmptyFields()
	{
		var noLines = new DialogueDefinition { Id = "empty" };
		Assert.Throws<InvalidDataException>(() => noLines.EnsureValid());

		var emptyFields = new DialogueDefinition
		{
			Id = "broken",
			Lines = new[]
			{
				new DialogueLine { Speaker = "", PortraitId = "portrait-elder", Text = "Hello." },
				new DialogueLine { Speaker = "Elder", PortraitId = "", Text = "Hello." },
				new DialogueLine { Speaker = "Elder", PortraitId = "portrait-elder", Text = "   " }
			}
		};
		var exception = Assert.Throws<InvalidDataException>(() => emptyFields.EnsureValid());
		Assert.Contains("line 1 has an empty speaker", exception.Message, StringComparison.Ordinal);
		Assert.Contains("line 2 has an empty portraitId", exception.Message, StringComparison.Ordinal);
		Assert.Contains("line 3 has empty text", exception.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void ShippedDialogues_AreLinearWithSpeakerPortraitAndText()
	{
		var data = LoadData();

		Assert.Equal(8, data.Dialogues.Count);
		foreach (var dialogue in data.Dialogues)
		{
			Assert.NotEmpty(dialogue.Lines);
			foreach (var line in dialogue.Lines)
			{
				Assert.False(string.IsNullOrWhiteSpace(line.Speaker));
				Assert.False(string.IsNullOrWhiteSpace(line.PortraitId));
				Assert.False(string.IsNullOrWhiteSpace(line.Text));
			}
		}

		var wren = data.Dialogues.Single(dialogue => dialogue.Id == "wren-child");
		Assert.Contains(wren.Lines, line => line.PortraitId == "portrait-wren");
		Assert.Contains(wren.Lines, line => line.PortraitId == "portrait-baker");
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}
}
