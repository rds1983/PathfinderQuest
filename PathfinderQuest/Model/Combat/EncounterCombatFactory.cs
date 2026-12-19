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
			var monster = ResolveMonster(encounter, enemyGroup, data);
			for (var count = 0; count < enemyGroup.Count; count++)
			{
				var column = enemyIndex / rowSpan;
				var x = gridWidth - 2 - column;
				var y = 1 + enemyIndex % rowSpan;
				if (x <= gridWidth / 2 - 1)
					throw new InvalidDataException($"Encounter '{encounter.Id}' contains more enemies than the combat grid can fit.");
				combatants.Add(CreateEnemy(encounter, monster, enemyIndex, x, y));
				enemyIndex++;
			}
		}

		return new CombatEngine(combatants, random ?? new Random(), gridWidth, gridHeight, isPositionless: true);
	}

	private static MonsterDefinition ResolveMonster(EncounterDefinition encounter, EncounterEnemy enemyGroup, GameData data)
	{
		var monster = enemyGroup.Monster;
		if (monster is null && !string.IsNullOrWhiteSpace(enemyGroup.MonsterId))
		{
			monster = data.Monsters.FirstOrDefault(candidate => string.Equals(candidate.Id, enemyGroup.MonsterId, StringComparison.Ordinal));
			if (monster is null)
				throw new InvalidDataException($"Encounter '{encounter.Id}' references unknown monster '{enemyGroup.MonsterId}'.");
		}
		if (monster is null)
			monster = data.Monsters.FirstOrDefault(candidate => string.Equals(candidate.Name, enemyGroup.Name, StringComparison.OrdinalIgnoreCase));
		if (monster is null)
			throw new InvalidDataException($"Encounter '{encounter.Id}' enemy '{enemyGroup.Name}' has no matching monster definition.");
		return monster;
	}

	private static Combatant CreateEnemy(EncounterDefinition encounter, MonsterDefinition monster, int index, int x, int y)
	{
		return new Combatant
		{
			Id = $"enemy:{encounter.Id}:{index}",
			Name = monster.Name,
			Team = CombatTeam.Enemies,
			MaxHitPoints = monster.MaxHitPoints,
			ArmorClass = monster.ArmorClass,
			Fortitude = monster.Fortitude,
			Reflex = monster.Reflex,
			Will = monster.Will,
			InitiativeModifier = monster.InitiativeModifier,
			SpeedFeet = monster.SpeedFeet,
			MeleeAttackBonus = monster.MeleeAttackBonus,
			RangedAttackBonus = monster.RangedAttackBonus,
			SpellAttackBonus = monster.SpellAttackBonus,
			SpellSaveDC = monster.SpellSaveDC,
			Attacks = monster.Attacks
				.Select(attack => new CombatAttack
				{
					Name = attack.Name,
					AttackBonus = attack.AttackBonus,
					DamageDice = attack.DamageDice,
					DamageBonus = attack.DamageBonus,
					DamageType = attack.DamageType,
					ReachTiles = attack.ReachTiles
				})
				.ToArray(),
			Abilities = monster.Abilities,
			Resistances = monster.Resistances,
			Weaknesses = monster.Weaknesses,
			SpriteId = monster.SpriteId,
			AiProfile = monster.AiProfile,
			X = x,
			Y = y
		};
	}
}
