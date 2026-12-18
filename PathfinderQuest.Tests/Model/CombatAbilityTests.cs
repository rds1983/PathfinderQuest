using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class CombatAbilityTests
{
	[Fact]
	public void AttackAbility_ResolvesSpellAttack_AndSpendsActions()
	{
		var data = LoadData();
		var fireBolt = data.Abilities.Single(ability => ability.Id == "fire-bolt");
		var caster = CreateCaster("wizard", new[] { fireBolt }, spellAttackBonus: 7);
		var target = CreateEnemy("goblin", armorClass: 18, maxHitPoints: 30);
		target.X = 4;
		target.Y = 1;
		var engine = new CombatEngine(new[] { caster, target }, new SequenceRandom(15, 5, 12, 5), 10, 8);

		var result = engine.TryUseAbility(target, fireBolt);

		Assert.NotNull(result);
		Assert.Equal(CombatDegreeOfSuccess.Success, result.Check.Degree);
		Assert.Equal(19, result.Check.Total);
		Assert.Equal(5, result.Damage);
		Assert.Equal(25, target.CurrentHitPoints);
		Assert.Equal(2, engine.ActionsRemaining);
		Assert.Equal(1, engine.AttacksThisTurn);
	}

	[Fact]
	public void AttackAbility_AppliesActionCostCriticalDamageAndMultiAttackPenalty()
	{
		var data = LoadData();
		var powerStrike = data.Abilities.Single(ability => ability.Id == "power-strike");
		var caster = CreateCaster("fighter", new[] { powerStrike }, meleeAttackBonus: 6);
		var target = CreateEnemy("orc", armorClass: 20, maxHitPoints: 50);
		var engine = new CombatEngine(new[] { caster, target }, new SequenceRandom(15, 5, 20, 5), 10, 8);

		var result = engine.TryUseAbility(target, powerStrike);

		Assert.NotNull(result);
		Assert.Equal(CombatDegreeOfSuccess.CriticalSuccess, result.Check.Degree);
		Assert.Equal(18, result.Damage);
		Assert.Equal(32, target.CurrentHitPoints);
		Assert.Equal(1, engine.ActionsRemaining);
		Assert.Null(engine.TryUseAbility(target, powerStrike));
		Assert.Equal(1, engine.ActionsRemaining);
	}

	[Fact]
	public void SaveAbility_AppliesBasicSaveDamage()
	{
		var data = LoadData();
		var burningHands = data.Abilities.Single(ability => ability.Id == "burning-hands");
		var caster = CreateCaster("wizard", new[] { burningHands }, spellSaveDC: 15);
		var target = CreateEnemy("bandit", armorClass: 14, maxHitPoints: 30, reflex: 3);
		target.X = 3;
		target.Y = 1;
		var engine = new CombatEngine(new[] { caster, target }, new SequenceRandom(15, 5, 10, 4), 10, 8);

		var result = engine.TryUseAbility(target, burningHands);

		Assert.NotNull(result);
		Assert.Equal(CombatDegreeOfSuccess.Failure, result.Check.Degree);
		Assert.Equal(13, result.Check.Total);
		Assert.Equal(5, result.Damage);
		Assert.Equal(25, target.CurrentHitPoints);
		Assert.Equal(1, engine.ActionsRemaining);
	}

	[Fact]
	public void SaveAbility_AppliesConditionOnFailedSave()
	{
		var data = LoadData();
		var demoralize = data.Abilities.Single(ability => ability.Id == "demoralize");
		var caster = CreateCaster("fighter", new[] { demoralize }, spellSaveDC: 15);
		var target = CreateEnemy("goblin", armorClass: 14, maxHitPoints: 20, will: 3);
		target.X = 4;
		target.Y = 1;
		var engine = new CombatEngine(new[] { caster, target }, new SequenceRandom(15, 5, 10), 10, 8);

		var result = engine.TryUseAbility(target, demoralize);

		Assert.NotNull(result);
		Assert.Equal(CombatDegreeOfSuccess.Failure, result.Check.Degree);
		Assert.Equal(1, target.GetConditionValue(CombatCondition.Frightened));
		Assert.Contains(CombatCondition.Frightened, result.AppliedConditions);
		Assert.Equal(0, result.Damage);
		Assert.Equal(2, engine.ActionsRemaining);
	}

	[Fact]
	public void AutomaticHealAbility_HealsAllyAndCapsAtMaximumHitPoints()
	{
		var data = LoadData();
		var heal = data.Abilities.Single(ability => ability.Id == "heal");
		var caster = CreateCaster("cleric", new[] { heal });
		var ally = CreateAlly("brann", maxHitPoints: 20);
		ally.CurrentHitPoints = 18;
		var enemy = CreateEnemy("goblin", armorClass: 14, maxHitPoints: 20);
		enemy.X = 8;
		var engine = new CombatEngine(new[] { caster, ally, enemy }, new SequenceRandom(15, 5, 5, 6), 10, 8);

		var result = engine.TryUseAbility(ally, heal);

		Assert.NotNull(result);
		Assert.Null(result.Check);
		Assert.Equal(2, result.Healing);
		Assert.Equal(20, ally.CurrentHitPoints);
		Assert.Equal(1, engine.ActionsRemaining);
	}

	[Fact]
	public void Consumable_UsesSharedInventoryAndConsumesItem()
	{
		var data = LoadData();
		var potion = data.Items.Single(item => item.Id == "healing-potion");
		var caster = CreateCaster("hero", Array.Empty<CombatAbilityDefinition>());
		var ally = CreateAlly("ally", maxHitPoints: 20);
		ally.CurrentHitPoints = 5;
		var enemy = CreateEnemy("goblin", armorClass: 14, maxHitPoints: 20);
		enemy.X = 8;
		var inventory = new Inventory(0);
		inventory.AddItem(potion, 2);
		var engine = new CombatEngine(new[] { caster, ally, enemy }, new SequenceRandom(15, 5, 5, 5), 10, 8);

		var result = engine.TryUseConsumable(ally, potion, inventory);

		Assert.NotNull(result);
		Assert.Equal(7, result.Healing);
		Assert.Equal(12, ally.CurrentHitPoints);
		Assert.Equal(1, inventory.GetCount(potion));
		Assert.Equal(2, engine.ActionsRemaining);

		inventory.RemoveItem(potion);
		Assert.Null(engine.TryUseConsumable(ally, potion, inventory));
		Assert.Equal(2, engine.ActionsRemaining);
	}

	[Fact]
	public void Abilities_ValidateTargetsRangeActionsAndKnownAbilities()
	{
		var data = LoadData();
		var powerStrike = data.Abilities.Single(ability => ability.Id == "power-strike");
		var heal = data.Abilities.Single(ability => ability.Id == "heal");
		var caster = CreateCaster("fighter", new[] { powerStrike });
		var target = CreateEnemy("goblin", armorClass: 14, maxHitPoints: 20);
		target.X = 3;
		target.Y = 1;
		var engine = new CombatEngine(new[] { caster, target }, new SequenceRandom(15, 5), 10, 8);

		Assert.Null(engine.TryUseAbility(target, powerStrike));
		target.X = 2;
		target.Y = 1;
		Assert.Null(engine.TryUseAbility(target, heal));
		Assert.Null(engine.TryUseAbility(target, data.Abilities.Single(ability => ability.Id == "fire-bolt")));
		Assert.True(engine.TrySpendActions(2));
		Assert.Null(engine.TryUseAbility(target, powerStrike));
	}

	[Fact]
	public void FromCharacter_IncludesClassAbilitiesAndSpellStatistics()
	{
		var data = LoadData();
		var hero = CharacterBuilder.Create(
			data,
			"Lira",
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

		var combatant = Combatant.FromCharacter(hero, CombatTeam.Party, 1, 1);

		Assert.Equal(hero.Class.Abilities, combatant.Abilities);
		var trainedBonus = Proficiency.GetBonus(ProficiencyRank.Trained, hero.Level);
		Assert.Equal(hero.AbilityScores.GetModifier(Ability.Intelligence) + trainedBonus, combatant.SpellAttackBonus);
		Assert.Equal(10 + combatant.SpellAttackBonus, combatant.SpellSaveDC);
		Assert.Equal(hero.AbilityScores.GetModifier(Ability.Dexterity) + trainedBonus, combatant.RangedAttackBonus);
		Assert.Contains(combatant.Abilities, ability => ability.Id == "fire-bolt");
	}

	private static Combatant CreateCaster(
		string id,
		CombatAbilityDefinition[] abilities,
		int meleeAttackBonus = 6,
		int spellAttackBonus = 6,
		int spellSaveDC = 14)
	{
		return new Combatant
		{
			Id = id,
			Name = id,
			Team = CombatTeam.Party,
			MaxHitPoints = 20,
			ArmorClass = 14,
			Fortitude = 3,
			Reflex = 3,
			Will = 3,
			InitiativeModifier = 5,
			MeleeAttackBonus = meleeAttackBonus,
			RangedAttackBonus = 6,
			SpellAttackBonus = spellAttackBonus,
			SpellSaveDC = spellSaveDC,
			Attacks = new[]
			{
				new CombatAttack { Name = "Strike", AttackBonus = 6, DamageDice = "1d6", DamageBonus = 1 }
			},
			Abilities = abilities,
			X = 1,
			Y = 1
		};
	}

	private static Combatant CreateEnemy(string id, int armorClass, int maxHitPoints, int reflex = 3, int will = 3)
	{
		return new Combatant
		{
			Id = id,
			Name = id,
			Team = CombatTeam.Enemies,
			MaxHitPoints = maxHitPoints,
			ArmorClass = armorClass,
			Fortitude = 3,
			Reflex = reflex,
			Will = will,
			InitiativeModifier = 2,
			Attacks = new[]
			{
				new CombatAttack { Name = "Claw", AttackBonus = 4, DamageDice = "1d4", DamageBonus = 0 }
			},
			X = 2,
			Y = 1
		};
	}

	private static Combatant CreateAlly(string id, int maxHitPoints)
	{
		return new Combatant
		{
			Id = id,
			Name = id,
			Team = CombatTeam.Party,
			MaxHitPoints = maxHitPoints,
			ArmorClass = 14,
			Fortitude = 3,
			Reflex = 3,
			Will = 3,
			InitiativeModifier = 2,
			Attacks = new[]
			{
				new CombatAttack { Name = "Strike", AttackBonus = 4, DamageDice = "1d6", DamageBonus = 0 }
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
