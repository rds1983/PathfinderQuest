namespace PathfinderQuest.Model;

public sealed class CombatEngine
{
	private readonly Random _random;
	private readonly List<Combatant> _turnOrder;
	private int _activeIndex;

	public CombatEngine(IReadOnlyList<Combatant> combatants, Random random, int gridWidth = 12, int gridHeight = 9)
	{
		ArgumentNullException.ThrowIfNull(combatants);
		ArgumentNullException.ThrowIfNull(random);
		if (combatants.Count == 0)
			throw new ArgumentException("Combat requires at least one combatant.", nameof(combatants));
		if (gridWidth <= 0)
			throw new ArgumentOutOfRangeException(nameof(gridWidth));
		if (gridHeight <= 0)
			throw new ArgumentOutOfRangeException(nameof(gridHeight));

		GridWidth = gridWidth;
		GridHeight = gridHeight;
		_random = random;
		Combatants = combatants.ToArray();

		var ids = new HashSet<string>(StringComparer.Ordinal);
		foreach (var combatant in Combatants)
		{
			if (combatant is null)
				throw new ArgumentException("Combatants cannot contain null.", nameof(combatants));
			if (string.IsNullOrWhiteSpace(combatant.Id))
				throw new ArgumentException("Combatant ids must be non-empty.", nameof(combatants));
			if (!ids.Add(combatant.Id))
				throw new ArgumentException($"Duplicate combatant id '{combatant.Id}'.", nameof(combatants));
			if (combatant.X < 0 || combatant.Y < 0 || combatant.X >= GridWidth || combatant.Y >= GridHeight)
				throw new ArgumentOutOfRangeException(nameof(combatants), $"Combatant '{combatant.Id}' starts outside the combat grid.");
			if (!Enum.IsDefined(typeof(CombatTeam), combatant.Team))
				throw new ArgumentException($"Combatant '{combatant.Id}' has an invalid team.", nameof(combatants));
		}

		foreach (var combatant in Combatants)
			combatant.Initiative = _random.Next(1, 21) + combatant.InitiativeModifier;

		_turnOrder = Combatants
			.OrderByDescending(combatant => combatant.Initiative)
			.ThenByDescending(combatant => combatant.InitiativeModifier)
			.ThenBy(combatant => combatant.Id, StringComparer.Ordinal)
			.ToList();

		Round = 1;
		_activeIndex = 0;
		UpdateOutcome();
		BeginTurn();
	}

	public int GridWidth { get; }
	public int GridHeight { get; }
	public IReadOnlyList<Combatant> Combatants { get; }
	public IReadOnlyList<Combatant> TurnOrder => _turnOrder;
	public int Round { get; private set; }
	public int ActionsRemaining { get; private set; }
	public int AttacksThisTurn { get; private set; }
	public CombatOutcome Outcome { get; private set; } = CombatOutcome.Ongoing;
	public bool IsOver => Outcome != CombatOutcome.Ongoing;
	public Combatant ActiveCombatant => _turnOrder.Count == 0 ? null : _turnOrder[_activeIndex];

	public bool TrySpendActions(int count)
	{
		if (count <= 0)
			throw new ArgumentOutOfRangeException(nameof(count));
		if (IsOver || ActiveCombatant is null || !ActiveCombatant.IsAlive || ActionsRemaining < count)
			return false;

		ActionsRemaining -= count;
		return true;
	}

	public bool TryMoveActive(int targetX, int targetY)
	{
		if (IsOver || ActiveCombatant is null || !ActiveCombatant.IsAlive || ActionsRemaining <= 0)
			return false;
		if (targetX < 0 || targetY < 0 || targetX >= GridWidth || targetY >= GridHeight)
			return false;
		if (IsOccupied(targetX, targetY, ActiveCombatant))
			return false;

		var distance = FindPathDistance(ActiveCombatant.X, ActiveCombatant.Y, targetX, targetY, ActiveCombatant);
		if (distance < 0 || distance > ActiveCombatant.StrideTiles)
			return false;

		ActiveCombatant.X = targetX;
		ActiveCombatant.Y = targetY;
		ActionsRemaining--;
		return true;
	}

	public CombatStrikeResult TryStrike(Combatant target, CombatAttack attack = null)
	{
		var attacker = ActiveCombatant;
		if (IsOver || attacker is null || !attacker.IsAlive || ActionsRemaining <= 0)
			return null;
		if (target is null || !target.IsAlive || ReferenceEquals(target, attacker))
			return null;

		var chosenAttack = attack ?? attacker.Attacks.FirstOrDefault();
		if (chosenAttack is null || (attack is not null && !attacker.Attacks.Contains(attack)))
			return null;

		var distance = Math.Abs(attacker.X - target.X) + Math.Abs(attacker.Y - target.Y);
		if (distance > chosenAttack.ReachTiles)
			return null;

		ActionsRemaining--;
		var roll = _random.Next(1, 21);
		var total = roll + GetAttackModifier(attacker, chosenAttack);
		var check = ResolveCheck(roll, total, GetEffectiveArmorClass(target));
		AttacksThisTurn++;

		var damage = 0;
		if (check.Degree == CombatDegreeOfSuccess.Success || check.Degree == CombatDegreeOfSuccess.CriticalSuccess)
		{
			damage = Math.Max(0, RollDamage(chosenAttack) - attacker.GetConditionValue(CombatCondition.Enfeebled));
			if (check.Degree == CombatDegreeOfSuccess.CriticalSuccess)
				damage *= 2;
			target.TakeDamage(damage);
			UpdateOutcome();
		}

		return new CombatStrikeResult(attacker, target, chosenAttack, check, damage, !target.IsAlive);
	}

	public CombatCheckResult RollSave(Combatant combatant, CombatSave save, int difficultyClass)
	{
		ArgumentNullException.ThrowIfNull(combatant);
		if (!combatant.IsAlive)
			throw new InvalidOperationException("Defeated combatants cannot roll saves.");

		var roll = _random.Next(1, 21);
		var total = roll + GetSaveModifier(combatant, save);
		return ResolveCheck(roll, total, difficultyClass);
	}

	public void ApplyDamage(Combatant target, int amount)
	{
		ArgumentNullException.ThrowIfNull(target);
		target.TakeDamage(amount);
		UpdateOutcome();
	}

	public void ApplyCondition(Combatant target, CombatCondition condition, int value = 1)
	{
		ArgumentNullException.ThrowIfNull(target);
		target.SetCondition(condition, value);
	}

	public int GetAttackModifier(Combatant attacker, CombatAttack attack)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(attack);

		var statusPenalty = Math.Max(
			attacker.GetConditionValue(CombatCondition.Frightened),
			Math.Max(
				attacker.GetConditionValue(CombatCondition.Sickened),
				attacker.GetConditionValue(CombatCondition.Enfeebled)));
		var penalty = statusPenalty;
		if (attacker.HasCondition(CombatCondition.Prone))
			penalty += 2;
		if (ReferenceEquals(attacker, ActiveCombatant))
			penalty += 5 * AttacksThisTurn;

		return attack.AttackBonus - penalty;
	}

	public int GetEffectiveArmorClass(Combatant target)
	{
		ArgumentNullException.ThrowIfNull(target);
		var armorClass = target.ArmorClass;
		if (target.HasCondition(CombatCondition.FlatFooted) || target.HasCondition(CombatCondition.Prone))
			armorClass -= 2;
		armorClass -= target.GetConditionValue(CombatCondition.Clumsy);
		return armorClass;
	}

	public int GetSaveModifier(Combatant combatant, CombatSave save)
	{
		ArgumentNullException.ThrowIfNull(combatant);
		var baseModifier = save switch
		{
			CombatSave.Fortitude => combatant.Fortitude,
			CombatSave.Reflex => combatant.Reflex,
			CombatSave.Will => combatant.Will,
			_ => throw new ArgumentOutOfRangeException(nameof(save))
		};

		var statusPenalty = Math.Max(
			combatant.GetConditionValue(CombatCondition.Frightened),
			combatant.GetConditionValue(CombatCondition.Sickened));
		if (save == CombatSave.Reflex)
			statusPenalty = Math.Max(statusPenalty, combatant.GetConditionValue(CombatCondition.Clumsy));

		return baseModifier - statusPenalty;
	}

	public bool EndTurn()
	{
		if (IsOver)
			return false;

		var active = ActiveCombatant;
		if (active is not null)
		{
			var frightened = active.GetConditionValue(CombatCondition.Frightened);
			if (frightened > 0)
				active.SetCondition(CombatCondition.Frightened, frightened - 1);
		}

		for (var step = 1; step <= _turnOrder.Count; step++)
		{
			var index = (_activeIndex + step) % _turnOrder.Count;
			if (index == 0)
				Round++;

			var candidate = _turnOrder[index];
			if (!candidate.IsAlive)
				continue;

			_activeIndex = index;
			BeginTurn();
			return true;
		}

		return false;
	}

	public static CombatDegreeOfSuccess DetermineDegree(int total, int dc, int naturalRoll)
	{
		var degree = total >= dc + 10
			? CombatDegreeOfSuccess.CriticalSuccess
			: total >= dc
				? CombatDegreeOfSuccess.Success
				: total <= dc - 10
					? CombatDegreeOfSuccess.CriticalFailure
					: CombatDegreeOfSuccess.Failure;

		if (naturalRoll == 20)
			degree = Upgrade(degree);
		else if (naturalRoll == 1)
			degree = Downgrade(degree);

		return degree;
	}

	private void BeginTurn()
	{
		ActionsRemaining = 3;
		AttacksThisTurn = 0;
		var active = ActiveCombatant;
		if (active is null)
			return;

		var stunned = active.GetConditionValue(CombatCondition.Stunned);
		if (stunned > 0)
		{
			ActionsRemaining = Math.Max(0, ActionsRemaining - stunned);
			active.SetCondition(CombatCondition.Stunned, stunned - 1);
		}
	}

	private void UpdateOutcome()
	{
		if (IsOver)
			return;

		var partyAlive = Combatants.Any(combatant => combatant.Team == CombatTeam.Party && combatant.IsAlive);
		var enemiesAlive = Combatants.Any(combatant => combatant.Team == CombatTeam.Enemies && combatant.IsAlive);
		if (!partyAlive)
			Outcome = CombatOutcome.Defeat;
		else if (!enemiesAlive)
			Outcome = CombatOutcome.Victory;
	}

	private CombatCheckResult ResolveCheck(int roll, int total, int dc)
	{
		return new CombatCheckResult(roll, total, dc, DetermineDegree(total, dc, roll));
	}

	private int RollDamage(CombatAttack attack)
	{
		var parts = attack.DamageDice.Split('d', StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != 2
			|| !int.TryParse(parts[0], out var diceCount)
			|| !int.TryParse(parts[1], out var dieSides)
			|| diceCount < 0
			|| dieSides < 1)
		{
			throw new InvalidOperationException($"Invalid damage dice '{attack.DamageDice}' on attack '{attack.Name}'.");
		}

		var total = attack.DamageBonus;
		for (var i = 0; i < diceCount; i++)
			total += _random.Next(1, dieSides + 1);
		return total;
	}

	private bool IsOccupied(int x, int y, Combatant ignore)
	{
		return Combatants.Any(combatant => combatant.IsAlive && !ReferenceEquals(combatant, ignore) && combatant.X == x && combatant.Y == y);
	}

	private int FindPathDistance(int startX, int startY, int targetX, int targetY, Combatant mover)
	{
		var visited = new bool[GridWidth, GridHeight];
		var queue = new Queue<(int X, int Y, int Distance)>();
		queue.Enqueue((startX, startY, 0));
		visited[startX, startY] = true;

		while (queue.Count > 0)
		{
			var (x, y, distance) = queue.Dequeue();
			if (x == targetX && y == targetY)
				return distance;
			if (distance >= mover.StrideTiles)
				continue;

			foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
			{
				var nextX = x + dx;
				var nextY = y + dy;
				if (nextX < 0 || nextY < 0 || nextX >= GridWidth || nextY >= GridHeight || visited[nextX, nextY])
					continue;
				if (IsOccupied(nextX, nextY, mover))
					continue;

				visited[nextX, nextY] = true;
				queue.Enqueue((nextX, nextY, distance + 1));
			}
		}

		return -1;
	}

	private static CombatDegreeOfSuccess Upgrade(CombatDegreeOfSuccess degree)
	{
		return degree switch
		{
			CombatDegreeOfSuccess.CriticalFailure => CombatDegreeOfSuccess.Failure,
			CombatDegreeOfSuccess.Failure => CombatDegreeOfSuccess.Success,
			CombatDegreeOfSuccess.Success => CombatDegreeOfSuccess.CriticalSuccess,
			_ => CombatDegreeOfSuccess.CriticalSuccess
		};
	}

	private static CombatDegreeOfSuccess Downgrade(CombatDegreeOfSuccess degree)
	{
		return degree switch
		{
			CombatDegreeOfSuccess.CriticalSuccess => CombatDegreeOfSuccess.Success,
			CombatDegreeOfSuccess.Success => CombatDegreeOfSuccess.Failure,
			CombatDegreeOfSuccess.Failure => CombatDegreeOfSuccess.CriticalFailure,
			_ => CombatDegreeOfSuccess.CriticalFailure
		};
	}
}
