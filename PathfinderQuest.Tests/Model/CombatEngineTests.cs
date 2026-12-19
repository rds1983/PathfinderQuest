using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class CombatEngineTests
{
	[Fact]
	public void Initiative_RollsAndOrdersCombatants_AndBeginsFirstTurn()
	{
		var party = CreateCombatant("hero", CombatTeam.Party, initiative: 5);
		var enemy = CreateCombatant("goblin", CombatTeam.Enemies, initiative: 2);
		var random = new SequenceRandom(10, 15);

		var engine = new CombatEngine(new[] { enemy, party }, random, 10, 8);

		Assert.Equal(1, engine.Round);
		Assert.Same(party, engine.ActiveCombatant);
		Assert.Equal(new[] { party, enemy }, engine.TurnOrder);
		Assert.Equal(3, engine.ActionsRemaining);
		Assert.Equal(CombatOutcome.Ongoing, engine.Outcome);
	}

	[Fact]
	public void ActionEconomy_AllowsThreeActions_AndStunnedReducesAtTurnStart()
	{
		var party = CreateCombatant("hero", CombatTeam.Party, initiative: 5);
		var enemy = CreateCombatant("goblin", CombatTeam.Enemies, initiative: 2);
		var engine = new CombatEngine(new[] { party, enemy }, new SequenceRandom(15, 5), 10, 8);

		Assert.True(engine.TrySpendActions(1));
		Assert.True(engine.TrySpendActions(2));
		Assert.False(engine.TrySpendActions(1));
		Assert.Equal(0, engine.ActionsRemaining);
		engine.EndTurn();

		engine.ApplyCondition(party, CombatCondition.Stunned, 2);
		engine.EndTurn();

		Assert.Same(party, engine.ActiveCombatant);
		Assert.Equal(1, engine.ActionsRemaining);
		Assert.Equal(1, party.GetConditionValue(CombatCondition.Stunned));

		engine.EndTurn();
		engine.EndTurn();
		Assert.Equal(2, engine.ActionsRemaining);
		Assert.False(party.HasCondition(CombatCondition.Stunned));
	}

	[Fact]
	public void GridMovement_SpendsActionAndRespectsRangeAndOccupancy()
	{
		var party = CreateCombatant("hero", CombatTeam.Party, initiative: 5);
		party.X = 1;
		party.Y = 1;
		var enemy = CreateCombatant("goblin", CombatTeam.Enemies, initiative: 2);
		enemy.X = 2;
		enemy.Y = 1;
		var engine = new CombatEngine(new[] { party, enemy }, new SequenceRandom(15, 5), 10, 8);

		Assert.True(engine.TryMoveActive(4, 2));
		Assert.Equal(4, party.X);
		Assert.Equal(2, party.Y);
		Assert.Equal(2, engine.ActionsRemaining);

		Assert.False(engine.TryMoveActive(2, 1));
		Assert.False(engine.TryMoveActive(10, 2));
		Assert.False(engine.TryMoveActive(9, 7));
		Assert.Equal(2, engine.ActionsRemaining);
	}

	[Fact]
	public void Strike_ResolvesAgainstAC_AndAppliesDamageAndMultiAttackPenalty()
	{
		var attacker = CreateAttacker("hero", attackBonus: 6, damageBonus: 2, damageDice: "1d8");
		var target = CreateTarget("goblin", armorClass: 16, maxHitPoints: 40);
		var attack = attacker.Attacks[0];
		var random = new SequenceRandom(
			15, 5,
			10, 5,
			10, 3);
		var engine = new CombatEngine(new[] { attacker, target }, random, 10, 8);

		var first = engine.TryStrike(target);

		Assert.NotNull(first);
		Assert.Equal(CombatDegreeOfSuccess.Success, first.Check.Degree);
		Assert.Equal(16, first.Check.Total);
		Assert.Equal(7, first.Damage);
		Assert.Equal(33, target.CurrentHitPoints);
		Assert.Equal(2, engine.ActionsRemaining);
		Assert.Equal(1, engine.AttacksThisTurn);

		var second = engine.TryStrike(target);

		Assert.NotNull(second);
		Assert.Equal(CombatDegreeOfSuccess.Failure, second.Check.Degree);
		Assert.Equal(11, second.Check.Total);
		Assert.Equal(0, second.Damage);
		Assert.Equal(33, target.CurrentHitPoints);
		Assert.Equal(2, engine.AttacksThisTurn);
		Assert.Equal(1, engine.ActionsRemaining);

		Assert.Null(engine.TryStrike(target, new CombatAttack { Name = "Cheat", AttackBonus = 99 }));
		Assert.Equal(1, engine.ActionsRemaining);
		Assert.True(engine.TrySpendActions(1));
		Assert.Equal(0, engine.ActionsRemaining);
	}

	[Fact]
	public void Strike_CriticalHitDoublesDamage_AndNaturalTwentyUpgrades()
	{
		var attacker = CreateAttacker("hero", attackBonus: 5, damageBonus: 2, damageDice: "1d8");
		var target = CreateTarget("goblin", armorClass: 20, maxHitPoints: 50);
		var engine = new CombatEngine(new[] { attacker, target }, new SequenceRandom(15, 5, 20, 5), 10, 8);

		var result = engine.TryStrike(target);

		Assert.NotNull(result);
		Assert.Equal(CombatDegreeOfSuccess.CriticalSuccess, result.Check.Degree);
		Assert.Equal(14, result.Damage);
		Assert.Equal(36, target.CurrentHitPoints);
	}

	[Theory]
	[InlineData(20, 25, 20, CombatDegreeOfSuccess.CriticalSuccess)]
	[InlineData(1, 21, 20, CombatDegreeOfSuccess.Failure)]
	[InlineData(10, 15, 15, CombatDegreeOfSuccess.Success)]
	[InlineData(10, 5, 15, CombatDegreeOfSuccess.CriticalFailure)]
	public void DetermineDegree_AppliesCriticalThresholdsAndNaturalRolls(int roll, int total, int dc, CombatDegreeOfSuccess expected)
	{
		Assert.Equal(expected, CombatEngine.DetermineDegree(total, dc, roll));
	}

	[Fact]
	public void Conditions_AffectAttackDefenseAndSaves()
	{
		var attacker = CreateAttacker("hero", attackBonus: 6, damageBonus: 2, damageDice: "1d8");
		var target = CreateTarget("goblin", armorClass: 16, maxHitPoints: 30);
		var engine = new CombatEngine(new[] { attacker, target }, new SequenceRandom(15, 5), 10, 8);
		var attack = attacker.Attacks[0];

		Assert.Equal(6, engine.GetAttackModifier(attacker, attack));
		Assert.Equal(16, engine.GetEffectiveArmorClass(target));

		attacker.SetCondition(CombatCondition.Frightened, 2);
		attacker.SetCondition(CombatCondition.Sickened, 1);
		Assert.Equal(4, engine.GetAttackModifier(attacker, attack));
		Assert.Equal(-2, engine.GetSaveModifier(attacker, CombatSave.Will) - attacker.Will);

		attacker.SetCondition(CombatCondition.Prone, 1);
		Assert.Equal(2, engine.GetAttackModifier(attacker, attack));

		attacker.SetCondition(CombatCondition.Enfeebled, 2);
		Assert.Equal(2, engine.GetAttackModifier(attacker, attack));

		target.SetCondition(CombatCondition.FlatFooted, 1);
		Assert.Equal(14, engine.GetEffectiveArmorClass(target));

		target.SetCondition(CombatCondition.Prone, 1);
		Assert.Equal(14, engine.GetEffectiveArmorClass(target));

		target.SetCondition(CombatCondition.Clumsy, 2);
		Assert.Equal(12, engine.GetEffectiveArmorClass(target));
		Assert.Equal(-2, engine.GetSaveModifier(target, CombatSave.Reflex) - target.Reflex);

		engine.EndTurn();
		engine.EndTurn();
		Assert.Equal(1, attacker.GetConditionValue(CombatCondition.Frightened));
	}

	[Fact]
	public void RollSave_UsesSaveModifiersAndDegreeRules()
	{
		var party = CreateCombatant("hero", CombatTeam.Party, initiative: 5);
		var enemy = CreateCombatant("goblin", CombatTeam.Enemies, initiative: 2);
		var engine = new CombatEngine(new[] { party, enemy }, new SequenceRandom(15, 10, 15, 20), 10, 8);
		party.SetCondition(CombatCondition.Clumsy, 1);

		Assert.Same(party, engine.ActiveCombatant);
		var save = engine.RollSave(party, CombatSave.Reflex, 15);

		Assert.Equal(15, save.Roll);
		Assert.Equal(party.Reflex - 1 + 15, save.Total);
		Assert.Equal(CombatDegreeOfSuccess.Success, save.Degree);
	}

	[Fact]
	public void Damage_DefeatsCombatants_AndSetsOutcome()
	{
		var attacker = CreateAttacker("hero", attackBonus: 10, damageBonus: 5, damageDice: "1d8");
		var target = CreateTarget("goblin", armorClass: 10, maxHitPoints: 3);
		var engine = new CombatEngine(new[] { attacker, target }, new SequenceRandom(15, 5, 18, 6), 10, 8);

		var result = engine.TryStrike(target);

		Assert.NotNull(result);
		Assert.True(result.TargetDefeated);
		Assert.False(target.IsAlive);
		Assert.Equal(CombatOutcome.Victory, engine.Outcome);
		Assert.True(engine.IsOver);
		Assert.False(engine.EndTurn());
	}

	[Fact]
	public void Retreat_SetsRetreatedOutcome()
	{
		var attacker = CreateAttacker("hero", attackBonus: 6, damageBonus: 2, damageDice: "1d8");
		var target = CreateTarget("goblin", armorClass: 14, maxHitPoints: 20);
		var engine = new CombatEngine(new[] { attacker, target }, new SequenceRandom(15, 5), 10, 8);

		Assert.True(engine.Retreat());
		Assert.Equal(CombatOutcome.Retreated, engine.Outcome);
		Assert.True(engine.IsOver);
		Assert.False(engine.Retreat());
		Assert.Null(engine.TryStrike(target));
	}

	[Fact]
	public void PositionlessCombat_IgnoresRangeAndDisallowsMovement()
	{
		var attacker = CreateAttacker("hero", attackBonus: 6, damageBonus: 2, damageDice: "1d8");
		attacker.X = 1;
		attacker.Y = 1;
		var target = CreateTarget("goblin", armorClass: 14, maxHitPoints: 20);
		target.X = 9;
		target.Y = 6;
		var engine = new CombatEngine(new[] { attacker, target }, new SequenceRandom(15, 5, 10, 4), 10, 8, isPositionless: true);

		Assert.True(engine.IsPositionless);
		Assert.Empty(engine.GetReachableCells(attacker));
		Assert.False(engine.TryMoveActive(2, 1));
		var result = engine.TryStrike(target);

		Assert.NotNull(result);
		Assert.Equal(CombatDegreeOfSuccess.Success, result.Check.Degree);
		Assert.Equal(6, result.Damage);
		Assert.Equal(14, target.CurrentHitPoints);
		Assert.Equal(2, engine.ActionsRemaining);
	}

	[Fact]
	public void FromCharacter_BuildsCombatantFromCharacterAndEquippedWeapon()
	{
		var data = LoadData();
		var dagger = data.Items.Single(item => item.Id == "dagger");
		var armor = data.Items.Single(item => item.Id == "leather-armor");
		var hero = CharacterBuilder.Create(
			data,
			"Aria",
			"human",
			"human-skilled",
			"acolyte",
			"wizard",
			Ability.Intelligence,
			new Dictionary<Ability, int>
			{
				[Ability.Strength] = 2,
				[Ability.Dexterity] = 2,
				[Ability.Constitution] = 1,
				[Ability.Charisma] = 1
			},
			new[] { Skill.Arcana, Skill.Crafting });
		hero.Equip(dagger);
		hero.Equip(armor);

		var combatant = Combatant.FromCharacter(hero, CombatTeam.Party, 2, 3);

		Assert.Equal(hero.Name, combatant.Name);
		Assert.Equal(hero.MaxHitPoints, combatant.MaxHitPoints);
		Assert.Equal(hero.ArmorClass, combatant.ArmorClass);
		Assert.Equal(hero.Fortitude, combatant.Fortitude);
		Assert.Equal(hero.Reflex, combatant.Reflex);
		Assert.Equal(hero.Will, combatant.Will);
		Assert.Equal(hero.Perception, combatant.InitiativeModifier);
		Assert.Equal(hero.Ancestry.Speed, combatant.SpeedFeet);
		Assert.Equal(2, combatant.X);
		Assert.Equal(3, combatant.Y);
		var attack = Assert.Single(combatant.Attacks);
		Assert.Equal("Dagger", attack.Name);
		Assert.Equal(hero.AbilityScores.GetModifier(Ability.Strength) + Proficiency.GetBonus(ProficiencyRank.Trained, hero.Level), attack.AttackBonus);
		Assert.Equal("1d4", attack.DamageDice);
		Assert.Equal("piercing", attack.DamageType);
		Assert.Equal(hero.AbilityScores.GetModifier(Ability.Strength), attack.DamageBonus);
	}

	private static Combatant CreateCombatant(string id, CombatTeam team, int initiative = 0)
	{
		return new Combatant
		{
			Id = id,
			Name = id,
			Team = team,
			MaxHitPoints = 20,
			ArmorClass = 14,
			Fortitude = 3,
			Reflex = 3,
			Will = 3,
			InitiativeModifier = initiative,
			Attacks = new[]
			{
				new CombatAttack { Name = "Strike", AttackBonus = 4, DamageDice = "1d6", DamageBonus = 1 }
			},
			X = 0,
			Y = 0
		};
	}

	private static Combatant CreateAttacker(string id, int attackBonus, int damageBonus, string damageDice)
	{
		return new Combatant
		{
			Id = id,
			Name = id,
			Team = CombatTeam.Party,
			MaxHitPoints = 30,
			ArmorClass = 14,
			Fortitude = 4,
			Reflex = 4,
			Will = 4,
			InitiativeModifier = 5,
			Attacks = new[]
			{
				new CombatAttack { Name = "Weapon", AttackBonus = attackBonus, DamageDice = damageDice, DamageBonus = damageBonus }
			},
			X = 1,
			Y = 1
		};
	}

	private static Combatant CreateTarget(string id, int armorClass, int maxHitPoints)
	{
		return new Combatant
		{
			Id = id,
			Name = id,
			Team = CombatTeam.Enemies,
			MaxHitPoints = maxHitPoints,
			ArmorClass = armorClass,
			Fortitude = 3,
			Reflex = 3,
			Will = 3,
			InitiativeModifier = 2,
			Attacks = new[]
			{
				new CombatAttack { Name = "Claw", AttackBonus = 4, DamageDice = "1d4", DamageBonus = 0 }
			},
			X = 2,
			Y = 1
		};
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}

	private sealed class SequenceRandom : Random
	{
		private readonly Queue<int> _rolls;

		public SequenceRandom(params int[] rolls) : base(0)
		{
			_rolls = new Queue<int>(rolls);
		}

		public override int Next(int maxValue)
		{
			if (maxValue <= 1)
				return 0;
			return Next(0, maxValue);
		}

		public override int Next(int minValue, int maxValue)
		{
			if (_rolls.Count == 0)
				throw new InvalidOperationException("SequenceRandom ran out of rolls.");
			var roll = _rolls.Dequeue();
			var range = maxValue - minValue;
			if (range <= 1)
				return minValue;
			return minValue + ((roll - 1) % range);
		}
	}
}
