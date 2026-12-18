using PathfinderQuest.Model;

namespace PathfinderQuest.Data;

public static class FightSetLoader
{
	private const string Prefix = "Fights/";

	public static EncounterDefinition Load(JsonDataLoader loader, string fileName)
	{
		ArgumentNullException.ThrowIfNull(loader);
		var normalized = NormalizeFileName(fileName);
		var fight = loader.Load<EncounterDefinition>($"{Prefix}{normalized}", $"{Prefix}schema.json");
		fight.EnsureValid();
		return fight;
	}

	public static string NormalizeFileName(string fileName)
	{
		if (string.IsNullOrWhiteSpace(fileName))
			throw new ArgumentException("Fight JSON file name is required.", nameof(fileName));

		var normalized = fileName.Trim().Replace('\\', '/');
		if (normalized.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
			normalized = normalized[Prefix.Length..];
		if (string.IsNullOrWhiteSpace(normalized)
			|| normalized.Contains('/', StringComparison.Ordinal)
			|| normalized.Contains("..", StringComparison.Ordinal))
		{
			throw new ArgumentException($"Fight file '{fileName}' must be a file name inside the Fights folder.", nameof(fileName));
		}

		if (!normalized.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
			normalized += ".json";
		if (normalized.Length <= ".json".Length)
			throw new ArgumentException($"Fight file '{fileName}' must have a non-empty name.", nameof(fileName));

		return normalized;
	}
}
