using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class EnemyAiTests
{
	[Fact]
	public void Brute_UsesHighestWeightAbility_ThenSpendsRemainingActions()
	{
		var data = LoadData();
		var profile = data.AiProfiles.Single(candidate => candidate.Id == "brute");
		var powerStrike = data.Abilities.Single(ability => ability.Id == "power-strike");
		var demoralize = data.Abilities.Single(ability => ability.Id == "demoralize");
		var enemy = CreateEnemy("orc", profile, new[] { powerStrike, demoralize }, meleeAttackBonus: 6);
		var target = CreatePartyMember("hero", maxHitPoints: 40, armorClass: 18);
		target.X = 2;
		target.Y = 1;
		var engine = new CombatEngine(new[] { enemy, target }, new SequenceRandom(15, 5, 12, 5, 10), 10, 8);

		var actions = new List<EnemyAiAction>();
		var acted = engine.RunAiTurn(actions.Add);

		Assert.True(acted);
		Assert.Equal(0, engine.ActionsRemaining);
		Assert.Equal(31, target.CurrentHitPoints);
		Assert.Equal(2, engine.AttacksThisTurn);
		Assert.Equal(2, actions.Count);
		Assert.Equal(EnemyAiActionKind.Ability, actions[0].Kind);
		Assert.Equal("power-strike", actions[0].Ability.Ability.Id);
		Assert.Equal(EnemyAiActionKind.Strike, actions[1].Kind);
		Assert.NotNull(actions[1].Strike);
	}

	[Fact]
	public void TryTakeAction_ExecutesOneActionAtATime()
	{
		var data = LoadData();
		var profile = data.AiProfiles.Single(candidate => candidate.Id == "brute");
		var powerStrike = data.Abilities.Single(ability => ability.Id == "power-strike");
		var enemy = CreateEnemy("orc", profile, new[] { powerStrike }, meleeAttackBonus: 6);
		var target = CreatePartyMember("hero", maxHitPoints: 40, armorClass: 18);
		target.X = 2;
		target.Y = 1;
		var engine = new CombatEngine(new[] { enemy, target }, new SequenceRandom(15, 5, 12, 5), 10, 8);

		var first = EnemyAi.TryTakeAction(engine);

		Assert.NotNull(first);
		Assert.Equal(EnemyAiActionKind.Ability, first.Kind);
		Assert.Equal("power-strike", first.Ability.Ability.Id);
		Assert.Equal(31, target.CurrentHitPoints);
		Assert.Equal(1, engine.ActionsRemaining);
	}

	[Fact]
	public void Caster_MovesToPreferredRange_ThenCastsAttacks()
	{
		var data = LoadData();
		var profile = data.AiProfiles.Single(candidate => candidate.Id == "caster");
		var fireBolt = data.Abilities.Single(ability => ability.Id == "fire-bolt");
		var burningHands = data.Abilities.Single(ability => ability.Id == "burning-hands");
		var heal = data.Abilities.Single(ability => ability.Id == "heal");
		var enemy = CreateEnemy("acolyte", profile, new[] { fireBolt, burningHands, heal }, spellAttackBonus: 6);
		var target = CreatePartyMember("hero", maxHitPoints: 30);
		target.X = 9;
		target.Y = 1;
		var engine = new CombatEngine(new[] { enemy, target }, new SequenceRandom(15, 5, 15, 4, 15, 4), 12, 9);

		var acted = engine.RunAiTurn();

		Assert.True(acted);
		Assert.Equal(5, enemy.X);
		Assert.Equal(1, enemy.Y);
		Assert.Equal(0, engine.ActionsRemaining);
		Assert.Equal(22, target.CurrentHitPoints);
	}

	[Fact]
	public void Skirmisher_RetreatsWhenWounded()
	{
		var data = LoadData();
		var profile = data.AiProfiles.Single(candidate => candidate.Id == "skirmisher");
		var enemy = CreateEnemy("raider", profile, Array.Empty<CombatAbilityDefinition>(), maxHitPoints: 40);
		enemy.CurrentHitPoints = 10;
		enemy.X = 5;
		enemy.Y = 5;
		var target = CreatePartyMember("hero", maxHitPoints: 20);
		target.X = 5;
		target.Y = 3;
		var engine = new CombatEngine(new[] { enemy, target }, new SequenceRandom(15, 5), 12, 9);

		var acted = engine.RunAiTurn();

		Assert.True(acted);
		Assert.True(Manhattan(enemy.X, enemy.Y, target.X, target.Y) > 2);
		Assert.Equal(20, target.CurrentHitPoints);
	}

	[Fact]
	public void LowestHitPointsTargeting_SelectsWeakestEnemy_NotNearest()
	{
		var data = LoadData();
		var fireBolt = data.Abilities.Single(ability => ability.Id == "fire-bolt");
		var profile = new EnemyAiProfileDefinition
		{
			Id = "test-lowest-hp",
			Name = "Test Lowest HP",
			Description = "Targets the weakest foe.",
			Targeting = EnemyAiTargeting.LowestHitPoints,
			PreferredRangeTiles = 4,
			BasicAttackWeight = 0,
			AbilityWeights = new[] { new EnemyAiAbilityWeight { AbilityId = "fire-bolt", Weight = 10 } }
		};
		var enemy = CreateEnemy("caster", profile, new[] { fireBolt }, spellAttackBonus: 5);
		var nearTarget = CreatePartyMember("near", maxHitPoints: 20);
		nearTarget.X = 2;
		nearTarget.Y = 1;
		var farWeakTarget = CreatePartyMember("far", maxHitPoints: 3);
		farWeakTarget.X = 4;
		farWeakTarget.Y = 1;
		var engine = new CombatEngine(new[] { enemy, nearTarget, farWeakTarget }, new SequenceRandom(15, 5, 5, 15, 4), 10, 8);
		Assert.True(engine.TrySpendActions(2));

		var acted = engine.RunAiTurn();

		Assert.True(acted);
		Assert.False(farWeakTarget.IsAlive);
		Assert.Equal(20, nearTarget.CurrentHitPoints);
		Assert.Equal(0, engine.ActionsRemaining);
	}

	[Fact]
	public void SupportAbility_HealsWoundedSelf()
	{
		var data = LoadData();
		var heal = data.Abilities.Single(ability => ability.Id == "heal");
		var profile = new EnemyAiProfileDefinition
		{
			Id = "test-healer",
			Name = "Test Healer",
			Description = "Heals itself when wounded.",
			Targeting = EnemyAiTargeting.Nearest,
			PreferredRangeTiles = 1,
			BasicAttackWeight = 0,
			AbilityWeights = new[] { new EnemyAiAbilityWeight { AbilityId = "heal", Weight = 50 } }
		};
		var enemy = CreateEnemy("healer", profile, new[] { heal });
		enemy.CurrentHitPoints = 5;
		var target = CreatePartyMember("hero", maxHitPoints: 20);
		target.X = 4;
		target.Y = 1;
		var engine = new CombatEngine(new[] { enemy, target }, new SequenceRandom(15, 5, 6), 10, 8);

		var acted = engine.RunAiTurn();

		Assert.True(acted);
		Assert.Equal(15, enemy.CurrentHitPoints);
		Assert.Equal(1, engine.ActionsRemaining);
	}

	[Fact]
	public void RunAiTurn_ReturnsFalse_WhenActiveEnemyHasNoProfile()
	{
		var enemy = CreateEnemy("goblin", aiProfile: null, Array.Empty<CombatAbilityDefinition>());
		var target = CreatePartyMember("hero", maxHitPoints: 20);
		target.X = 3;
		var engine = new CombatEngine(new[] { enemy, target }, new SequenceRandom(15, 5), 10, 8);

		Assert.False(engine.RunAiTurn());
	}

	private static Combatant CreateEnemy(
		string id,
		EnemyAiProfileDefinition? aiProfile,
		CombatAbilityDefinition[] abilities,
		int maxHitPoints = 20,
		int meleeAttackBonus = 5,
		int spellAttackBonus = 5)
	{
		return new Combatant
		{
			Id = id,
			Name = id,
			Team = CombatTeam.Enemies,
			MaxHitPoints = maxHitPoints,
			ArmorClass = 14,
			Fortitude = 3,
			Reflex = 3,
			Will = 3,
			InitiativeModifier = 5,
			MeleeAttackBonus = meleeAttackBonus,
			RangedAttackBonus = 5,
			SpellAttackBonus = spellAttackBonus,
			SpellSaveDC = 14,
			Attacks = new[]
			{
				new CombatAttack { Name = "Strike", AttackBonus = 6, DamageDice = "1d6", DamageBonus = 1 }
			},
			Abilities = abilities,
			AiProfile = aiProfile,
			X = 1,
			Y = 1
		};
	}

	private static Combatant CreatePartyMember(string id, int maxHitPoints, int armorClass = 14)
	{
		return new Combatant
		{
			Id = id,
			Name = id,
			Team = CombatTeam.Party,
			MaxHitPoints = maxHitPoints,
			ArmorClass = armorClass,
			Fortitude = 3,
			Reflex = 3,
			Will = 3,
			InitiativeModifier = 2,
			Attacks = new[]
			{
				new CombatAttack { Name = "Strike", AttackBonus = 4, DamageDice = "1d6", DamageBonus = 0 }
			},
			X = 1,
			Y = 2
		};
	}

	private static int Manhattan(int x1, int y1, int x2, int y2)
	{
		return Math.Abs(x1 - x2) + Math.Abs(y1 - y2);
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
