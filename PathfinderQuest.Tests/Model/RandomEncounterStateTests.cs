using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class RandomEncounterStateTests
{
	[Fact]
	public void Tick_ReturnsEncounterAfterConfiguredSteps_AndResetsTimer()
	{
		var encounter = CreateEncounter("wolves");
		var settings = new MapRandomEncounterSettings
		{
			MinSteps = 2,
			MaxSteps = 2,
			Entries = new[] { new MapRandomEncounterEntry { Weight = 1, Encounter = encounter } }
		};
		var state = new RandomEncounterState(seed: 123);

		Assert.Null(state.Tick(settings));
		Assert.Equal(1, state.StepsRemaining);

		var result = state.Tick(settings);

		Assert.Same(encounter, result);
		Assert.Equal(2, state.StepsRemaining);
		Assert.Null(state.Tick(settings));
	}

	[Fact]
	public void Tick_NullSettings_ReturnsNullAndClearsCounter()
	{
		var state = new RandomEncounterState(seed: 1);

		Assert.Null(state.Tick(null));
		Assert.Equal(0, state.StepsRemaining);
	}

	[Fact]
	public void Reset_InvalidRange_Throws()
	{
		var state = new RandomEncounterState(seed: 1);
		var settings = new MapRandomEncounterSettings
		{
			MinSteps = 4,
			MaxSteps = 2,
			Entries = new[] { new MapRandomEncounterEntry { Weight = 1, Encounter = CreateEncounter("a") } }
		};

		Assert.Throws<ArgumentOutOfRangeException>(() => state.Reset(settings));
	}

	[Fact]
	public void PickEncounter_UsesWeights()
	{
		var common = CreateEncounter("common");
		var rare = CreateEncounter("rare");
		var settings = new MapRandomEncounterSettings
		{
			MinSteps = 1,
			MaxSteps = 1,
			Entries = new[]
			{
				new MapRandomEncounterEntry { Weight = 3, Encounter = common },
				new MapRandomEncounterEntry { Weight = 1, Encounter = rare }
			}
		};
		var random = new Random(7);
		var commonCount = 0;
		var rareCount = 0;

		for (var i = 0; i < 400; i++)
		{
			var picked = settings.PickEncounter(random);
			if (ReferenceEquals(picked, common))
				commonCount++;
			else if (ReferenceEquals(picked, rare))
				rareCount++;
		}

		Assert.True(commonCount > rareCount, $"Expected common ({commonCount}) > rare ({rareCount}).");
		Assert.True(rareCount > 0);
		Assert.Equal(400, commonCount + rareCount);
	}

	[Fact]
	public void PickEncounter_EmptyOrInvalidSettings_Throws()
	{
		var random = new Random(1);
		Assert.Throws<InvalidOperationException>(() => new MapRandomEncounterSettings().PickEncounter(random));

		var invalidWeight = new MapRandomEncounterSettings
		{
			Entries = new[] { new MapRandomEncounterEntry { Weight = 0, Encounter = CreateEncounter("bad") } }
		};
		Assert.Throws<InvalidOperationException>(() => invalidWeight.PickEncounter(random));
	}

	[Fact]
	public void EncounterDefinition_EnsureValid_RejectsMalformedData()
	{
		var encounter = new EncounterDefinition { Id = "bad", Enemies = new[] { new EncounterEnemy { Name = "", Count = 0 } } };

		var ex = Assert.Throws<InvalidDataException>(() => encounter.EnsureValid());
		Assert.Contains("name", ex.Message);
		Assert.Contains("description", ex.Message);
		Assert.Contains("empty name", ex.Message);
		Assert.Contains("non-positive count", ex.Message);
	}

	private static EncounterDefinition CreateEncounter(string id)
	{
		return new EncounterDefinition
		{
			Id = id,
			Name = id,
			Description = "Test encounter.",
			Enemies = new[] { new EncounterEnemy { Name = "Goblin", Count = 1 } }
		};
	}
}
