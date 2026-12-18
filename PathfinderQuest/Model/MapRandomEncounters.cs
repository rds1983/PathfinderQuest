using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class MapRandomEncounterSettings
{
	public int MinSteps { get; init; } = 1;
	public int MaxSteps { get; init; } = 1;
	public MapRandomEncounterEntry[] Entries { get; init; } = Array.Empty<MapRandomEncounterEntry>();

	public EncounterDefinition PickEncounter(Random random)
	{
		ArgumentNullException.ThrowIfNull(random);
		if (Entries is null || Entries.Length == 0)
			throw new InvalidOperationException("Random encounter table has no entries.");

		var totalWeight = 0;
		foreach (var entry in Entries)
		{
			if (entry.Weight < 1)
				throw new InvalidOperationException($"Encounter '{entry.Encounter?.Id}' has non-positive weight.");
			totalWeight += entry.Weight;
		}

		var roll = random.Next(totalWeight);
		foreach (var entry in Entries)
		{
			if (roll < entry.Weight)
				return entry.Encounter;
			roll -= entry.Weight;
		}

		return Entries[^1].Encounter;
	}
}

public sealed class MapRandomEncounterEntry
{
	public int Weight { get; init; } = 1;

	[JsonPropertyName("encounterId")]
	[JsonConverter(typeof(EncounterReferenceJsonConverter))]
	public required EncounterDefinition Encounter { get; set; }
}

public sealed class RandomEncounterState
{
	private readonly Random _random;

	public int StepsRemaining { get; private set; }

	public RandomEncounterState(int? seed = null)
	{
		_random = seed.HasValue ? new Random(seed.Value) : new Random();
	}

	public void Reset(MapRandomEncounterSettings settings)
	{
		if (settings is null || settings.Entries is null || settings.Entries.Length == 0)
		{
			StepsRemaining = 0;
			return;
		}

		if (settings.MinSteps < 1 || settings.MaxSteps < settings.MinSteps)
			throw new ArgumentOutOfRangeException(nameof(settings), "Random encounter step range is invalid.");

		StepsRemaining = _random.Next(settings.MinSteps, settings.MaxSteps + 1);
	}

	public EncounterDefinition Tick(MapRandomEncounterSettings settings)
	{
		if (settings is null || settings.Entries is null || settings.Entries.Length == 0)
		{
			StepsRemaining = 0;
			return null;
		}

		if (StepsRemaining <= 0)
			Reset(settings);

		StepsRemaining--;
		if (StepsRemaining > 0)
			return null;

		var encounter = settings.PickEncounter(_random);
		Reset(settings);
		return encounter;
	}
}
