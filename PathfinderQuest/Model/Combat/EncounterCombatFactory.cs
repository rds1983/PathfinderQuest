using PathfinderQuest.Data;

namespace PathfinderQuest.Model;

public static class EncounterCombatFactory
{
	public const int DefaultGridWidth = 11;
	public const int DefaultGridHeight = 7;

	public static CombatEngine Create(
		EncounterDefinition encounter,
		IReadOnlyList<PathfinderCharacter> party,
		GameData data,
		Random random = null,
		int gridWidth = DefaultGridWidth,
		int gridHeight = DefaultGridHeight)
	{
		ArgumentNullException.ThrowIfNull(encounter);
		ArgumentNullException.ThrowIfNull(party);
		ArgumentNullException.ThrowIfNull(data);
		if (party.Count == 0)
			throw new ArgumentException("Combat requires at least one party member.", nameof(party));
		if (gridWidth < 4 || gridHeight < 3)
			throw new ArgumentOutOfRangeException(nameof(gridWidth), "Combat grid must be at least 4x3.");

		var combatants = new List<Combatant>();
		var rowSpan = gridHeight - 2;
		for (var i = 0; i < party.Count; i++)
		{
			var x = Math.Min(gridWidth / 2 - 1, 1 + i / rowSpan);
			var y = 1 + i % rowSpan;
			combatants.Add(Combatant.FromCharacter(party[i], CombatTeam.Party, x, y));
		}

		var enemyIndex = 0;
		foreach (var enemyGroup in encounter.Enemies)
		{
			for (var count = 0; count < enemyGroup.Count; count++)
			{
				var column = enemyIndex / rowSpan;
				var x = gridWidth - 2 - column;
				var y = 1 + enemyIndex % rowSpan;
				if (x <= gridWidth / 2 - 1)
					throw new InvalidDataException($"Encounter '{encounter.Id}' contains more enemies than the combat grid can fit.");
				combatants.Add(CreateEnemy(encounter, enemyGroup.Name, enemyIndex, data, x, y));
				enemyIndex++;
			}
		}

		return new CombatEngine(combatants, random ?? new Random(), gridWidth, gridHeight, isPositionless: true);
	}

	private static Combatant CreateEnemy(EncounterDefinition encounter, string enemyName, int index, GameData data, int x, int y)
	{
		var maxHitPoints = encounter.Danger switch
		{
			DangerLevel.Easy => 12,
			DangerLevel.Moderate => 15,
			DangerLevel.Hard => 22,
			DangerLevel.Deadly => 30,
			DangerLevel.Impossible => 45,
			_ => 15
		};
		var armorClass = encounter.Danger switch
		{
			DangerLevel.Easy => 13,
			DangerLevel.Moderate => 14,
			DangerLevel.Hard => 15,
			DangerLevel.Deadly => 17,
			DangerLevel.Impossible => 18,
			_ => 14
		};
		var attackBonus = encounter.Danger switch
		{
			DangerLevel.Easy => 4,
			DangerLevel.Moderate => 5,
			DangerLevel.Hard => 6,
			DangerLevel.Deadly => 7,
			DangerLevel.Impossible => 8,
			_ => 5
		};
		var damageDice = "1d6";
		var damageBonus = 1;
		var damageType = "slashing";
		var profileId = "skirmisher";
		var abilityIds = new List<string>();
		var lowerName = enemyName.ToLowerInvariant();

		if (lowerName.Contains("dire"))
		{
			maxHitPoints += 6;
			attackBonus += 1;
			damageDice = "1d8";
			damageBonus = 2;
			damageType = "piercing";
			profileId = "brute";
		}
		else if (lowerName.Contains("wolf"))
		{
			damageType = "piercing";
		}
		else if (lowerName.Contains("bandit"))
		{
			damageDice = "1d8";
		}
		else if (lowerName.Contains("spider"))
		{
			maxHitPoints += 2;
			damageType = "piercing";
		}
		else if (lowerName.Contains("skeleton"))
		{
			maxHitPoints = Math.Max(12, maxHitPoints - 4);
			damageType = "slashing";
		}
		else if (lowerName.Contains("zombie"))
		{
			maxHitPoints += 4;
			damageBonus = 2;
			damageType = "bludgeoning";
		}
		else if (lowerName.Contains("dragon"))
		{
			maxHitPoints = Math.Max(maxHitPoints, 45);
			armorClass = Math.Max(armorClass, 17);
			attackBonus = Math.Max(attackBonus, 8);
			damageDice = "1d10";
			damageBonus = 4;
			damageType = "slashing";
			profileId = "brute";
			abilityIds.Add("power-strike");
		}
		else if (lowerName.Contains("troll"))
		{
			maxHitPoints = 55;
			armorClass = 16;
			attackBonus = 7;
			damageDice = "1d10";
			damageBonus = 4;
			damageType = "bludgeoning";
			profileId = "brute";
			abilityIds.Add("power-strike");
		}
		else if (lowerName.Contains("statue") || lowerName.Contains("sentinel"))
		{
			maxHitPoints = 32;
			armorClass = 17;
			attackBonus = 6;
			damageDice = "1d8";
			damageBonus = 3;
			damageType = "bludgeoning";
			profileId = "brute";
			abilityIds.Add("power-strike");
		}

		var abilities = abilityIds
			.Select(id => data.Abilities.FirstOrDefault(ability => string.Equals(ability.Id, id, StringComparison.Ordinal)))
			.Where(ability => ability is not null)
			.ToArray();
		var profile = data.AiProfiles.FirstOrDefault(candidate => string.Equals(candidate.Id, profileId, StringComparison.Ordinal))
			?? data.AiProfiles.FirstOrDefault();

		return new Combatant
		{
			Id = $"enemy:{encounter.Id}:{index}",
			Name = enemyName,
			Team = CombatTeam.Enemies,
			MaxHitPoints = maxHitPoints,
			ArmorClass = armorClass,
			Fortitude = 3,
			Reflex = 3,
			Will = 3,
			InitiativeModifier = 2,
			SpeedFeet = 25,
			MeleeAttackBonus = attackBonus,
			RangedAttackBonus = attackBonus,
			SpellAttackBonus = attackBonus,
			SpellSaveDC = 10 + attackBonus,
			Attacks = new[]
			{
				new CombatAttack
				{
					Name = lowerName.Contains("wolf") || lowerName.Contains("spider") ? "Bite" : "Strike",
					AttackBonus = attackBonus,
					DamageDice = damageDice,
					DamageBonus = damageBonus,
					DamageType = damageType
				}
			},
			Abilities = abilities,
			AiProfile = profile,
			X = x,
			Y = y
		};
	}
}
