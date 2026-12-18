using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class DialogueDefinition
{
	public string Id { get; init; } = string.Empty;
	public DialogueLine[] Lines { get; init; } = Array.Empty<DialogueLine>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (Lines is null || Lines.Length == 0)
			errors.Add("lines must contain at least one line.");
		else
		{
			for (var i = 0; i < Lines.Length; i++)
			{
				var line = Lines[i];
				if (line is null)
				{
					errors.Add($"line {i + 1} is missing.");
					continue;
				}

				if (string.IsNullOrWhiteSpace(line.Speaker))
					errors.Add($"line {i + 1} has an empty speaker.");
				if (string.IsNullOrWhiteSpace(line.PortraitId))
					errors.Add($"line {i + 1} has an empty portraitId.");
				if (string.IsNullOrWhiteSpace(line.Text))
					errors.Add($"line {i + 1} has empty text.");
			}
		}

		if (errors.Count > 0)
			throw new InvalidDataException($"Dialogue '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}

public sealed class DialogueLine
{
	public string Speaker { get; init; } = string.Empty;
	public string PortraitId { get; init; } = string.Empty;
	public string Text { get; init; } = string.Empty;
}

public sealed class DialogueReferenceJsonConverter : JsonConverter<DialogueDefinition>
{
	public override DialogueDefinition Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException("A dialogue reference must be a dialogue id string.");

		return new DialogueDefinition { Id = reader.GetString() ?? string.Empty };
	}

	public override void Write(Utf8JsonWriter writer, DialogueDefinition value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}
