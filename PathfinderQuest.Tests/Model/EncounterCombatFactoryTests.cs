using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class EncounterCombatFactoryTests
{
	[Fact]
	public void Create_BuildsPartyAndEncounterEnemiesWithProfilesAndUniquePositions()
	{
		var data = LoadData();
		var party = data.Companions.Take(2).Select(companion => companion.Character).ToArray();
		var encounter = data.Encounters.Single(candidate => candidate.Id == "goblin-raiders");

		var engine = EncounterCombatFactory.Create(encounter, party, data, new Random(1));

		Assert.Equal(5, engine.Combatants.Count);
		Assert.Equal(2, engine.Combatants.Count(combatant => combatant.Team == CombatTeam.Party));
		Assert.Equal(3, engine.Combatants.Count(combatant => combatant.Team == CombatTeam.Enemies));
		Assert.Equal(EncounterCombatFactory.DefaultGridWidth, engine.GridWidth);
		Assert.Equal(EncounterCombatFactory.DefaultGridHeight, engine.GridHeight);
		Assert.Equal(CombatOutcome.Ongoing, engine.Outcome);
		Assert.True(engine.IsPositionless);

		var partyCombatants = engine.Combatants.Where(combatant => combatant.Team == CombatTeam.Party).ToArray();
		for (var i = 0; i < party.Length; i++)
		{
			Assert.Equal(party[i].Name, partyCombatants[i].Name);
			Assert.Equal(party[i].MaxHitPoints, partyCombatants[i].MaxHitPoints);
			Assert.Equal(party[i].ArmorClass, partyCombatants[i].ArmorClass);
		}

		var enemies = engine.Combatants.Where(combatant => combatant.Team == CombatTeam.Enemies).ToArray();
		Assert.All(enemies, enemy =>
		{
			Assert.Equal("Goblin Warrior", enemy.Name);
			Assert.Equal(15, enemy.MaxHitPoints);
			Assert.Equal(14, enemy.ArmorClass);
			Assert.NotNull(enemy.AiProfile);
			Assert.Equal("skirmisher", enemy.AiProfile.Id);
			Assert.Single(enemy.Attacks);
		});
		Assert.Equal(enemies.Length, enemies.Select(enemy => (enemy.X, enemy.Y)).Distinct().Count());
		Assert.All(engine.Combatants, combatant => Assert.InRange(combatant.X, 0, engine.GridWidth - 1));
		Assert.All(engine.Combatants, combatant => Assert.InRange(combatant.Y, 0, engine.GridHeight - 1));
	}

	[Fact]
	public void Create_AssignsSpecialEnemyStatsAndAbilities()
	{
		var data = LoadData();
		var party = data.Companions.Take(1).Select(companion => companion.Character).ToArray();
		var encounter = data.Encounters.Single(candidate => candidate.Id == "cave-troll");

		var engine = EncounterCombatFactory.Create(encounter, party, data, new Random(1));

		var troll = engine.Combatants.Single(combatant => combatant.Team == CombatTeam.Enemies);
		Assert.Equal("Troll", troll.Name);
		Assert.Equal(55, troll.MaxHitPoints);
		Assert.Equal(16, troll.ArmorClass);
		Assert.Equal("brute", troll.AiProfile.Id);
		Assert.Contains(troll.Abilities, ability => ability.Id == "power-strike");
		Assert.Equal("1d10", Assert.Single(troll.Attacks).DamageDice);
	}

	[Fact]
	public void Create_DragonFightSet_AssignsDragonStatsAndBruteProfile()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		var data = GameDataLoader.Load(loader);
		var party = data.Companions.Take(1).Select(companion => companion.Character).ToArray();
		var encounter = FightSetLoader.Load(loader, "dragons.json");

		var engine = EncounterCombatFactory.Create(encounter, party, data, new Random(1));

		var enemies = engine.Combatants.Where(combatant => combatant.Team == CombatTeam.Enemies).ToArray();
		Assert.Equal(2, enemies.Length);
		Assert.All(enemies, dragon =>
		{
			Assert.True(dragon.MaxHitPoints >= 45);
			Assert.True(dragon.ArmorClass >= 17);
			Assert.Equal("brute", dragon.AiProfile.Id);
			Assert.Contains(dragon.Abilities, ability => ability.Id == "power-strike");
			Assert.Equal("1d10", Assert.Single(dragon.Attacks).DamageDice);
		});
	}

	[Fact]
	public void Create_RejectsEmptyParty()
	{
		var data = LoadData();
		var encounter = data.Encounters.Single(candidate => candidate.Id == "wilds-wolves");

		Assert.Throws<ArgumentException>(() =>
			EncounterCombatFactory.Create(encounter, Array.Empty<PathfinderCharacter>(), data, new Random(1)));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}
}
