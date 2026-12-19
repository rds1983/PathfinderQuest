namespace PathfinderQuest.Model;

public sealed class CombatEngine
{
	private readonly Random _random;
	private readonly List<Combatant> _turnOrder;
	private int _activeIndex;

	public CombatEngine(IReadOnlyList<Combatant> combatants, Random random, int gridWidth = 12, int gridHeight = 9, bool isPositionless = false)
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
		IsPositionless = isPositionless;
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
	public bool IsPositionless { get; }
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
		if (IsPositionless || IsOver || ActiveCombatant is null || !ActiveCombatant.IsAlive || ActionsRemaining <= 0)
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
		if (!IsPositionless && distance > chosenAttack.ReachTiles)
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
			damage = ApplyDamageWithType(target, damage, chosenAttack.DamageType);
			UpdateOutcome();
		}

		return new CombatStrikeResult(attacker, target, chosenAttack, check, damage, !target.IsAlive);
	}

	public CombatAbilityResult TryUseAbility(Combatant target, CombatAbilityDefinition ability)
	{
		var caster = ActiveCombatant;
		if (IsOver || caster is null || !caster.IsAlive || ability is null)
			return null;
		if (ability.Kind == CombatAbilityKind.Consumable || !caster.Abilities.Contains(ability))
			return null;
		if (ActionsRemaining < ability.ActionCost || !IsValidAbilityTarget(caster, ability, target))
			return null;

		ActionsRemaining -= ability.ActionCost;
		return ResolveAbilityEffect(caster, ability, target);
	}

	public CombatAbilityResult TryUseConsumable(Combatant target, ItemDefinition item, Inventory inventory)
	{
		ArgumentNullException.ThrowIfNull(item);
		ArgumentNullException.ThrowIfNull(inventory);
		var caster = ActiveCombatant;
		if (IsOver || caster is null || !caster.IsAlive)
			return null;
		if (item.Kind != ItemKind.Consumable || item.Ability is null)
			return null;
		if (ActionsRemaining < item.Ability.ActionCost || inventory.GetCount(item) <= 0)
			return null;
		if (!IsValidAbilityTarget(caster, item.Ability, target))
			return null;
		if (!inventory.RemoveItem(item))
			return null;

		ActionsRemaining -= item.Ability.ActionCost;
		return ResolveAbilityEffect(caster, item.Ability, target);
	}

	public CombatCheckResult RollSave(Combatant combatant, CombatSave save, int difficultyClass)
	{
		ArgumentNullException.ThrowIfNull(combatant);
		if (!combatant.IsAlive)
			throw new InvalidOperationException("Defeated combatants cannot roll saves.");

		return ResolveSaveCheck(combatant, save, difficultyClass);
	}

	public void ApplyDamage(Combatant target, int amount)
	{
		ArgumentNullException.ThrowIfNull(target);
		target.TakeDamage(amount);
		UpdateOutcome();
	}

	public int CalculateDamage(Combatant target, int amount, string damageType)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount));

		var adjusted = amount;
		if (!string.IsNullOrWhiteSpace(damageType))
		{
			foreach (var weakness in target.Weaknesses)
			{
				if (string.Equals(weakness.DamageType, damageType, StringComparison.OrdinalIgnoreCase))
					adjusted += weakness.Value;
			}
			foreach (var resistance in target.Resistances)
			{
				if (string.Equals(resistance.DamageType, damageType, StringComparison.OrdinalIgnoreCase))
					adjusted = Math.Max(0, adjusted - resistance.Value);
			}
		}
		return adjusted;
	}

	private int ApplyDamageWithType(Combatant target, int amount, string damageType)
	{
		var adjusted = CalculateDamage(target, amount, damageType);
		target.TakeDamage(adjusted);
		return adjusted;
	}

	public void ApplyCondition(Combatant target, CombatCondition condition, int value = 1)
	{
		ArgumentNullException.ThrowIfNull(target);
		target.SetCondition(condition, value);
	}

	public bool Retreat()
	{
		if (IsOver)
			return false;
		Outcome = CombatOutcome.Retreated;
		return true;
	}

	public int GetAttackModifier(Combatant attacker, CombatAttack attack)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(attack);

		var penalty = GetAttackConditionPenalty(attacker);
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

	public bool RunAiTurn()
	{
		return EnemyAi.TakeTurn(this);
	}

	public bool RunAiTurn(Action<EnemyAiAction> onAction)
	{
		return EnemyAi.TakeTurn(this, onAction);
	}

	public IReadOnlyList<(int X, int Y)> GetReachableCells(Combatant combatant)
	{
		ArgumentNullException.ThrowIfNull(combatant);
		var results = new List<(int X, int Y)>();
		if (IsPositionless || !combatant.IsAlive)
			return results;

		var visited = new bool[GridWidth, GridHeight];
		var queue = new Queue<(int X, int Y, int Distance)>();
		queue.Enqueue((combatant.X, combatant.Y, 0));
		visited[combatant.X, combatant.Y] = true;

		while (queue.Count > 0)
		{
			var (x, y, distance) = queue.Dequeue();
			if (distance >= combatant.StrideTiles)
				continue;

			foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
			{
				var nextX = x + dx;
				var nextY = y + dy;
				if (nextX < 0 || nextY < 0 || nextX >= GridWidth || nextY >= GridHeight || visited[nextX, nextY])
					continue;
				if (IsOccupied(nextX, nextY, combatant))
					continue;

				visited[nextX, nextY] = true;
				results.Add((nextX, nextY));
				queue.Enqueue((nextX, nextY, distance + 1));
			}
		}

		return results;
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

	private CombatCheckResult ResolveSaveCheck(Combatant combatant, CombatSave save, int dc)
	{
		var roll = _random.Next(1, 21);
		var total = roll + GetSaveModifier(combatant, save);
		return ResolveCheck(roll, total, dc);
	}

	private int RollDamage(CombatAttack attack)
	{
		return RollDice(attack.DamageDice, $"attack '{attack.Name}'") + attack.DamageBonus;
	}

	private int RollDice(string expression, string context)
	{
		var parts = expression.Split('d', StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != 2
			|| !int.TryParse(parts[0], out var diceCount)
			|| !int.TryParse(parts[1], out var dieSides)
			|| diceCount < 1
			|| dieSides < 1)
		{
			throw new InvalidOperationException($"Invalid damage dice '{expression}' on {context}.");
		}

		var total = 0;
		for (var i = 0; i < diceCount; i++)
			total += _random.Next(1, dieSides + 1);
		return total;
	}

	private CombatAbilityResult ResolveAbilityEffect(Combatant caster, CombatAbilityDefinition ability, Combatant target)
	{
		CombatCheckResult check = null;
		var damage = 0;
		var healing = 0;
		var appliedConditions = new List<CombatCondition>();

		switch (ability.Resolution)
		{
			case CombatAbilityResolution.Attack:
			{
				var roll = _random.Next(1, 21);
				var total = roll + GetAbilityAttackBonus(caster, ability) - GetAttackConditionPenalty(caster) - 5 * AttacksThisTurn;
				check = ResolveCheck(roll, total, GetEffectiveArmorClass(target));
				AttacksThisTurn++;
				if (check.Degree == CombatDegreeOfSuccess.Success || check.Degree == CombatDegreeOfSuccess.CriticalSuccess)
				{
					if (!string.IsNullOrWhiteSpace(ability.DamageDice))
					{
						damage = Math.Max(0, RollDice(ability.DamageDice, $"ability '{ability.Id}'") + ability.DamageBonus);
						if (ability.AttackKind == CombatAttackKind.Melee)
							damage = Math.Max(0, damage - caster.GetConditionValue(CombatCondition.Enfeebled));
						if (check.Degree == CombatDegreeOfSuccess.CriticalSuccess)
							damage *= 2;
						damage = ApplyDamageWithType(target, damage, ability.DamageType);
					}

					appliedConditions.AddRange(ApplyAbilityConditions(target, ability));
					UpdateOutcome();
				}
				break;
			}
			case CombatAbilityResolution.Save:
			{
				check = ResolveSaveCheck(target, ability.Save!.Value, caster.SpellSaveDC);
				if (!string.IsNullOrWhiteSpace(ability.DamageDice))
				{
					var fullDamage = Math.Max(0, RollDice(ability.DamageDice, $"ability '{ability.Id}'") + ability.DamageBonus);
					damage = check.Degree switch
					{
						CombatDegreeOfSuccess.CriticalSuccess => 0,
						CombatDegreeOfSuccess.Success => fullDamage / 2,
						CombatDegreeOfSuccess.Failure => fullDamage,
						_ => fullDamage * 2
					};
					damage = ApplyDamageWithType(target, damage, ability.DamageType);
				}
				if (check.Degree == CombatDegreeOfSuccess.Failure || check.Degree == CombatDegreeOfSuccess.CriticalFailure)
					appliedConditions.AddRange(ApplyAbilityConditions(target, ability));
				UpdateOutcome();
				break;
			}
			case CombatAbilityResolution.Automatic:
			{
				if (!string.IsNullOrWhiteSpace(ability.HealDice))
				{
					var amount = Math.Max(0, RollDice(ability.HealDice, $"ability '{ability.Id}'") + ability.HealBonus);
					healing = target.Heal(amount);
				}
				if (!string.IsNullOrWhiteSpace(ability.DamageDice))
				{
					damage = Math.Max(0, RollDice(ability.DamageDice, $"ability '{ability.Id}'") + ability.DamageBonus);
					damage = ApplyDamageWithType(target, damage, ability.DamageType);
				}
				appliedConditions.AddRange(ApplyAbilityConditions(target, ability));
				UpdateOutcome();
				break;
			}
			default:
				throw new InvalidOperationException($"Unsupported ability resolution '{ability.Resolution}'.");
		}

		return new CombatAbilityResult(caster, ability, target, check, damage, healing, appliedConditions.ToArray(), !target.IsAlive);
	}

	private bool IsValidAbilityTarget(Combatant caster, CombatAbilityDefinition ability, Combatant target)
	{
		if (target is null || !target.IsAlive)
			return false;

		switch (ability.Target)
		{
			case CombatAbilityTarget.Self:
				return ReferenceEquals(target, caster);
			case CombatAbilityTarget.Ally:
				if (target.Team != caster.Team)
					return false;
				break;
			case CombatAbilityTarget.Enemy:
				if (target.Team == caster.Team)
					return false;
				break;
			default:
				throw new InvalidOperationException($"Unsupported ability target '{ability.Target}'.");
		}

		var distance = Math.Abs(caster.X - target.X) + Math.Abs(caster.Y - target.Y);
		return IsPositionless || distance <= ability.RangeTiles;
	}

	private int GetAbilityAttackBonus(Combatant caster, CombatAbilityDefinition ability)
	{
		return ability.AttackKind switch
		{
			CombatAttackKind.Melee => caster.MeleeAttackBonus,
			CombatAttackKind.Ranged => caster.RangedAttackBonus,
			CombatAttackKind.Spell => caster.SpellAttackBonus,
			_ => throw new InvalidOperationException($"Unsupported attack kind '{ability.AttackKind}'.")
		};
	}

	private static CombatCondition[] ApplyAbilityConditions(Combatant target, CombatAbilityDefinition ability)
	{
		if (ability.Conditions is null || ability.Conditions.Length == 0)
			return Array.Empty<CombatCondition>();

		var applied = new CombatCondition[ability.Conditions.Length];
		for (var i = 0; i < ability.Conditions.Length; i++)
		{
			var effect = ability.Conditions[i];
			target.SetCondition(effect.Condition, effect.Value);
			applied[i] = effect.Condition;
		}

		return applied;
	}

	private static int GetAttackConditionPenalty(Combatant attacker)
	{
		var penalty = Math.Max(
			attacker.GetConditionValue(CombatCondition.Frightened),
			Math.Max(
				attacker.GetConditionValue(CombatCondition.Sickened),
				attacker.GetConditionValue(CombatCondition.Enfeebled)));
		if (attacker.HasCondition(CombatCondition.Prone))
			penalty += 2;
		return penalty;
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
