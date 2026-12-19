using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class EncounterBuilderTests
{
	[Theory]
	[InlineData(1, 4, DangerLevel.Easy, 60)]
	[InlineData(1, 4, DangerLevel.Moderate, 120)]
	[InlineData(1, 4, DangerLevel.Hard, 200)]
	[InlineData(1, 4, DangerLevel.Deadly, 300)]
	[InlineData(1, 4, DangerLevel.Impossible, 400)]
	[InlineData(2, 2, DangerLevel.Moderate, 120)]
	[InlineData(5, 3, DangerLevel.Hard, 750)]
	public void GetExperienceBudget_ScalesWithLevelPartySizeAndDanger(int level, int partySize, DangerLevel danger, int expected)
	{
		Assert.Equal(expected, EncounterBuilder.GetExperienceBudget(level, partySize, danger));
	}

	[Fact]
	public void GetExperienceBudget_RejectsInvalidInputs()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => EncounterBuilder.GetExperienceBudget(0, 4, DangerLevel.Moderate));
		Assert.Throws<ArgumentOutOfRangeException>(() => EncounterBuilder.GetExperienceBudget(1, 0, DangerLevel.Moderate));
		Assert.Throws<ArgumentOutOfRangeException>(() => EncounterBuilder.GetExperienceBudget(1, 4, (DangerLevel)99));
	}

	[Fact]
	public void Build_MixedSylvanwoodEncounter_RespectsBudgetLevelsEnvironmentAndComposition()
	{
		var data = LoadData();
		var options = new EncounterBuildOptions
		{
			PartyLevel = 2,
			PartySize = 3,
			Danger = DangerLevel.Moderate,
			Composition = EncounterComposition.Mixed,
			Environment = "Sylvanwood",
			MaxEnemyCount = 5,
			Id = "test-sylvanwood",
			Name = "Sylvanwood Patrol"
		};

		var encounter = EncounterBuilder.Build(data, options, new Random(7));

		Assert.Equal("test-sylvanwood", encounter.Id);
		Assert.Equal("Sylvanwood Patrol", encounter.Name);
		Assert.Equal(DangerLevel.Moderate, encounter.Danger);
		Assert.NotEmpty(encounter.Enemies);
		Assert.InRange(encounter.Enemies.Sum(enemy => enemy.Count), 1, options.MaxEnemyCount);
		Assert.InRange(encounter.Experience, 1, EncounterBuilder.GetExperienceBudget(2, 3, DangerLevel.Moderate));
		Assert.All(encounter.Enemies, enemy =>
		{
			Assert.NotNull(enemy.Monster);
			Assert.Contains("Sylvanwood", enemy.Monster.Environment, StringComparison.OrdinalIgnoreCase);
			Assert.InRange(enemy.Monster.Level, 0, 4);
		});
		Assert.Equal(encounter.Enemies.Sum(enemy => enemy.Count * enemy.Monster.Experience), encounter.Experience);
		Assert.Equal(encounter.Enemies.Sum(enemy => enemy.Count * enemy.Monster.Gold), encounter.Gold);
		Assert.Equal(encounter.RewardItemIds.Length, encounter.RewardItems.Length);

		var party = data.Companions.Take(2).Select(companion => companion.Character).ToArray();
		var engine = EncounterCombatFactory.Create(encounter, party, data, new Random(1));
		Assert.Equal(party.Length + encounter.Enemies.Sum(enemy => enemy.Count), engine.Combatants.Count);
	}

	[Fact]
	public void Build_BossComposition_SelectsBossOrGuardianLeaderAndRespectsEnvironment()
	{
		var data = LoadData();
		var options = new EncounterBuildOptions
		{
			PartyLevel = 7,
			PartySize = 4,
			Danger = DangerLevel.Deadly,
			Composition = EncounterComposition.Boss,
			Environment = "Hollow Deep",
			MaxEnemyCount = 6
		};

		var encounter = EncounterBuilder.Build(data, options, new Random(3));

		Assert.NotEmpty(encounter.Enemies);
		Assert.All(encounter.Enemies, enemy =>
			Assert.Contains("Hollow Deep", enemy.Monster.Environment, StringComparison.OrdinalIgnoreCase));
		Assert.Equal(MonsterRole.Boss, encounter.Enemies[0].Monster.Role);
		Assert.DoesNotContain(encounter.Enemies, enemy => enemy.Monster.Id == "morvane");
		Assert.InRange(encounter.Experience, 1, EncounterBuilder.GetExperienceBudget(7, 4, DangerLevel.Deadly));
	}

	[Fact]
	public void Build_ExcludesUniqueBossesUnlessAllowed()
	{
		var data = LoadData();
		var options = new EncounterBuildOptions
		{
			PartyLevel = 9,
			PartySize = 4,
			Danger = DangerLevel.Impossible,
			Composition = EncounterComposition.Boss,
			Environment = "Hollow Deep final battle",
			MaxEnemyCount = 1
		};

		Assert.Throws<InvalidOperationException>(() => EncounterBuilder.Build(data, options, new Random(1)));

		var allowed = new EncounterBuildOptions
		{
			PartyLevel = 9,
			PartySize = 4,
			Danger = DangerLevel.Impossible,
			Composition = EncounterComposition.Boss,
			Environment = "Hollow Deep final battle",
			MaxEnemyCount = 1,
			AllowUniqueBosses = true
		};
		var encounter = EncounterBuilder.Build(data, allowed, new Random(1));
		Assert.Single(encounter.Enemies);
		Assert.Equal("morvane", encounter.Enemies[0].Monster.Id);
	}

	[Fact]
	public void Build_HordeComposition_UsesAllowedRolesAndThrowsWhenNothingMatches()
	{
		var data = LoadData();
		var options = new EncounterBuildOptions
		{
			PartyLevel = 2,
			PartySize = 4,
			Danger = DangerLevel.Hard,
			Composition = EncounterComposition.Horde,
			Environment = "Eastmarch",
			MaxEnemyCount = 6
		};

		var encounter = EncounterBuilder.Build(data, options, new Random(11));

		Assert.NotEmpty(encounter.Enemies);
		Assert.InRange(encounter.Experience, 1, EncounterBuilder.GetExperienceBudget(2, 4, DangerLevel.Hard));
		Assert.All(encounter.Enemies, enemy =>
			Assert.Contains(enemy.Monster.Role, new[] { MonsterRole.Minion, MonsterRole.Skirmisher }));
		Assert.Contains(encounter.Enemies, enemy => enemy.Monster.Role == MonsterRole.Minion);
		Assert.All(encounter.Enemies.Where(enemy => enemy.Monster.Role == MonsterRole.Minion), enemy => Assert.InRange(enemy.Count, 1, options.MaxEnemyCount));

		var impossible = new EncounterBuildOptions
		{
			PartyLevel = 1,
			PartySize = 1,
			Danger = DangerLevel.Easy,
			Environment = "No Such Environment",
			Composition = EncounterComposition.Mixed
		};
		Assert.Throws<InvalidOperationException>(() => EncounterBuilder.Build(data, impossible, new Random(1)));
	}

	[Fact]
	public void Build_PackComposition_PrefersBeastTypesAndCapsEnemyCount()
	{
		var data = LoadData();
		var options = new EncounterBuildOptions
		{
			PartyLevel = 3,
			PartySize = 4,
			Danger = DangerLevel.Deadly,
			Composition = EncounterComposition.Pack,
			Environment = "Eastmarch",
			MaxEnemyCount = 4
		};

		var encounter = EncounterBuilder.Build(data, options, new Random(5));

		Assert.InRange(encounter.Enemies.Sum(enemy => enemy.Count), 1, 4);
		Assert.All(encounter.Enemies, enemy => Assert.Contains(enemy.Monster.Type, new[]
		{
			MonsterType.Animal, MonsterType.Vermin, MonsterType.MagicalBeast, MonsterType.Dragon
		}));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}
}
