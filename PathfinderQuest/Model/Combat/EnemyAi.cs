namespace PathfinderQuest.Model;

public static class EnemyAi
{
	public static EnemyAiAction TryTakeAction(CombatEngine engine)
	{
		ArgumentNullException.ThrowIfNull(engine);
		var active = engine.ActiveCombatant;
		if (engine.IsOver || active is null || !active.IsAlive || active.Team != CombatTeam.Enemies || active.AiProfile is null)
			return null;

		var profile = active.AiProfile;
		var primaryTarget = SelectPrimaryTarget(engine, active, profile);
		if (primaryTarget is null)
			return null;

		EnemyAiAction result = null;
		if (ShouldRetreat(active, profile) && TryRetreat(engine, active, action => result = action))
			return result;
		if (TryUseBestAction(engine, active, profile, primaryTarget, action => result = action))
			return result;
		if (TryApproach(engine, active, profile, primaryTarget, action => result = action))
			return result;
		return null;
	}

	public static bool TakeTurn(CombatEngine engine)
	{
		return TakeTurn(engine, (Action<EnemyAiAction>)null);
	}

	public static bool TakeTurn(CombatEngine engine, Action<EnemyAiAction> onAction)
	{
		ArgumentNullException.ThrowIfNull(engine);
		var active = engine.ActiveCombatant;
		if (active is null || engine.IsOver || !active.IsAlive || active.Team != CombatTeam.Enemies || active.AiProfile is null)
			return false;

		return TakeTurn(engine, active, active.AiProfile, onAction);
	}

	public static bool TakeTurn(CombatEngine engine, Combatant combatant, EnemyAiProfileDefinition profile)
	{
		return TakeTurn(engine, combatant, profile, null);
	}

	public static bool TakeTurn(CombatEngine engine, Combatant combatant, EnemyAiProfileDefinition profile, Action<EnemyAiAction> onAction)
	{
		ArgumentNullException.ThrowIfNull(engine);
		ArgumentNullException.ThrowIfNull(combatant);
		ArgumentNullException.ThrowIfNull(profile);
		if (!ReferenceEquals(engine.ActiveCombatant, combatant) || engine.IsOver || !combatant.IsAlive)
			return false;

		var tookAction = false;
		for (var step = 0; step < 12 && !engine.IsOver && engine.ActionsRemaining > 0; step++)
		{
			if (!ReferenceEquals(engine.ActiveCombatant, combatant) || !combatant.IsAlive)
				break;

			var primaryTarget = SelectPrimaryTarget(engine, combatant, profile);
			if (primaryTarget is null)
				break;

			if (ShouldRetreat(combatant, profile))
			{
				if (TryRetreat(engine, combatant, onAction))
				{
					tookAction = true;
					continue;
				}

				if (TryUseBestAction(engine, combatant, profile, primaryTarget, onAction))
				{
					tookAction = true;
					continue;
				}

				break;
			}

			if (TryUseBestAction(engine, combatant, profile, primaryTarget, onAction))
			{
				tookAction = true;
				continue;
			}

			if (TryApproach(engine, combatant, profile, primaryTarget, onAction))
			{
				tookAction = true;
				continue;
			}

			break;
		}

		return tookAction;
	}

	private static bool TryUseBestAction(
		CombatEngine engine,
		Combatant combatant,
		EnemyAiProfileDefinition profile,
		Combatant primaryTarget,
		Action<EnemyAiAction> onAction)
	{
		AiActionOption best = null;

		if (profile.BasicAttackWeight > 0)
		{
			foreach (var attack in combatant.Attacks)
			{
				if (!engine.IsPositionless && Distance(combatant, primaryTarget) > attack.ReachTiles)
					continue;
				var option = new AiActionOption(null, attack, primaryTarget, profile.BasicAttackWeight, 1, $"attack:{attack.Name}");
				if (IsBetter(option, best))
					best = option;
			}
		}

		foreach (var abilityWeight in profile.AbilityWeights ?? Array.Empty<EnemyAiAbilityWeight>())
		{
			if (abilityWeight.Weight <= 0)
				continue;
			var ability = combatant.Abilities.FirstOrDefault(candidate => string.Equals(candidate.Id, abilityWeight.AbilityId, StringComparison.Ordinal));
			if (ability is null || ability.Kind == CombatAbilityKind.Consumable)
				continue;
			if (engine.ActionsRemaining < ability.ActionCost)
				continue;

			var target = SelectAbilityTarget(engine, combatant, ability, primaryTarget);
			if (target is null || !IsWithinAbilityRange(engine, combatant, ability, target))
				continue;

			var option = new AiActionOption(ability, null, target, abilityWeight.Weight, ability.ActionCost, $"ability:{ability.Id}");
			if (IsBetter(option, best))
				best = option;
		}

		if (best is null)
			return false;

		if (best.Ability is not null)
		{
			var abilityResult = engine.TryUseAbility(best.Target, best.Ability);
			if (abilityResult is null)
				return false;
			onAction?.Invoke(new EnemyAiAction(
				EnemyAiActionKind.Ability,
				combatant,
				combatant.X,
				combatant.Y,
				best.Target.X,
				best.Target.Y,
				null,
				abilityResult));
			return true;
		}

		var strikeResult = engine.TryStrike(best.Target, best.Attack);
		if (strikeResult is null)
			return false;
		onAction?.Invoke(new EnemyAiAction(
			EnemyAiActionKind.Strike,
			combatant,
			combatant.X,
			combatant.Y,
			best.Target.X,
			best.Target.Y,
			strikeResult,
			null));
		return true;
	}

	private static bool TryApproach(
		CombatEngine engine,
		Combatant combatant,
		EnemyAiProfileDefinition profile,
		Combatant primaryTarget,
		Action<EnemyAiAction> onAction)
	{
		if (engine.IsPositionless)
			return false;

		var maxRange = GetMaxOffensiveRange(combatant, profile);
		if (maxRange <= 0)
			return false;

		var preferredRange = profile.PreferredRangeTiles <= 0 ? maxRange : profile.PreferredRangeTiles;
		var desiredRange = Math.Max(1, Math.Min(preferredRange, maxRange));
		var currentDistance = Distance(combatant, primaryTarget);
		var currentScore = Math.Abs(currentDistance - desiredRange);

		(int X, int Y)? bestCell = null;
		var bestScore = int.MaxValue;
		foreach (var cell in engine.GetReachableCells(combatant))
		{
			var distance = Distance(cell.X, cell.Y, primaryTarget.X, primaryTarget.Y);
			var score = Math.Abs(distance - desiredRange);
			if (score < bestScore
				|| (score == bestScore && bestCell is not null && (cell.X < bestCell.Value.X || (cell.X == bestCell.Value.X && cell.Y < bestCell.Value.Y))))
			{
				bestScore = score;
				bestCell = cell;
			}
		}

		if (bestCell is null || bestScore >= currentScore)
			return false;

		var fromX = combatant.X;
		var fromY = combatant.Y;
		if (!engine.TryMoveActive(bestCell.Value.X, bestCell.Value.Y))
			return false;
		onAction?.Invoke(new EnemyAiAction(
			EnemyAiActionKind.Move,
			combatant,
			fromX,
			fromY,
			bestCell.Value.X,
			bestCell.Value.Y,
			null,
			null));
		return true;
	}

	private static bool TryRetreat(CombatEngine engine, Combatant combatant, Action<EnemyAiAction> onAction)
	{
		if (engine.IsPositionless)
			return false;

		var enemies = engine.Combatants
			.Where(candidate => candidate.IsAlive && candidate.Team != combatant.Team)
			.ToArray();
		if (enemies.Length == 0)
			return false;

		var currentSafety = enemies.Min(enemy => Distance(combatant.X, combatant.Y, enemy.X, enemy.Y));
		(int X, int Y)? bestCell = null;
		var bestSafety = currentSafety;
		foreach (var cell in engine.GetReachableCells(combatant))
		{
			var safety = enemies.Min(enemy => Distance(cell.X, cell.Y, enemy.X, enemy.Y));
			if (safety > bestSafety
				|| (safety == bestSafety && bestCell is not null && (cell.X < bestCell.Value.X || (cell.X == bestCell.Value.X && cell.Y < bestCell.Value.Y))))
			{
				bestSafety = safety;
				bestCell = cell;
			}
		}

		if (bestCell is null)
			return false;

		var fromX = combatant.X;
		var fromY = combatant.Y;
		if (!engine.TryMoveActive(bestCell.Value.X, bestCell.Value.Y))
			return false;
		onAction?.Invoke(new EnemyAiAction(
			EnemyAiActionKind.Move,
			combatant,
			fromX,
			fromY,
			bestCell.Value.X,
			bestCell.Value.Y,
			null,
			null));
		return true;
	}

	private static Combatant SelectPrimaryTarget(CombatEngine engine, Combatant combatant, EnemyAiProfileDefinition profile)
	{
		var enemies = engine.Combatants
			.Where(candidate => candidate.IsAlive && candidate.Team != combatant.Team)
			.ToList();
		if (enemies.Count == 0)
			return null;

		IOrderedEnumerable<Combatant> ordered = profile.Targeting switch
		{
			EnemyAiTargeting.Nearest => enemies
				.OrderBy(candidate => Distance(combatant, candidate))
				.ThenBy(candidate => candidate.CurrentHitPoints)
				.ThenBy(candidate => candidate.Id, StringComparer.Ordinal),
			EnemyAiTargeting.LowestHitPoints => enemies
				.OrderBy(candidate => candidate.CurrentHitPoints)
				.ThenBy(candidate => Distance(combatant, candidate))
				.ThenBy(candidate => candidate.Id, StringComparer.Ordinal),
			EnemyAiTargeting.LowestArmorClass => enemies
				.OrderBy(candidate => engine.GetEffectiveArmorClass(candidate))
				.ThenBy(candidate => Distance(combatant, candidate))
				.ThenBy(candidate => candidate.CurrentHitPoints)
				.ThenBy(candidate => candidate.Id, StringComparer.Ordinal),
			_ => throw new InvalidOperationException($"Unsupported targeting mode '{profile.Targeting}'.")
		};

		return ordered.First();
	}

	private static Combatant SelectAbilityTarget(CombatEngine engine, Combatant combatant, CombatAbilityDefinition ability, Combatant primaryTarget)
	{
		switch (ability.Target)
		{
			case CombatAbilityTarget.Self:
				return combatant;
			case CombatAbilityTarget.Enemy:
				return primaryTarget.IsAlive ? primaryTarget : null;
			case CombatAbilityTarget.Ally:
				if (string.IsNullOrWhiteSpace(ability.HealDice))
					return combatant;

				Combatant best = null;
				double bestRatio = double.MaxValue;
				foreach (var ally in engine.Combatants.Where(candidate => candidate.IsAlive && candidate.Team == combatant.Team))
				{
					if (ally.CurrentHitPoints >= ally.MaxHitPoints)
						continue;
					var ratio = (double)ally.CurrentHitPoints / ally.MaxHitPoints;
					if (ratio < bestRatio
						|| (Math.Abs(ratio - bestRatio) < 0.0001
							&& best is not null
							&& string.CompareOrdinal(ally.Id, best.Id) < 0))
					{
						best = ally;
						bestRatio = ratio;
					}
				}

				return best;
			default:
				throw new InvalidOperationException($"Unsupported ability target '{ability.Target}'.");
		}
	}

	private static bool IsWithinAbilityRange(CombatEngine engine, Combatant combatant, CombatAbilityDefinition ability, Combatant target)
	{
		if (ability.Target == CombatAbilityTarget.Self)
			return ReferenceEquals(combatant, target);
		return engine.IsPositionless || Distance(combatant, target) <= ability.RangeTiles;
	}

	private static bool ShouldRetreat(Combatant combatant, EnemyAiProfileDefinition profile)
	{
		return profile.RetreatBelowHitPointPercent > 0
			&& combatant.CurrentHitPoints * 100 <= combatant.MaxHitPoints * profile.RetreatBelowHitPointPercent;
	}

	private static int GetMaxOffensiveRange(Combatant combatant, EnemyAiProfileDefinition profile)
	{
		var maxRange = 0;
		if (profile.BasicAttackWeight > 0)
		{
			foreach (var attack in combatant.Attacks)
				maxRange = Math.Max(maxRange, attack.ReachTiles);
		}

		foreach (var abilityWeight in profile.AbilityWeights ?? Array.Empty<EnemyAiAbilityWeight>())
		{
			if (abilityWeight.Weight <= 0)
				continue;
			var ability = combatant.Abilities.FirstOrDefault(candidate => string.Equals(candidate.Id, abilityWeight.AbilityId, StringComparison.Ordinal));
			if (ability is null || ability.Target != CombatAbilityTarget.Enemy)
				continue;
			maxRange = Math.Max(maxRange, ability.RangeTiles);
		}

		return maxRange;
	}

	private static bool IsBetter(AiActionOption candidate, AiActionOption current)
	{
		if (current is null)
			return true;
		if (candidate.Weight != current.Weight)
			return candidate.Weight > current.Weight;
		if (candidate.ActionCost != current.ActionCost)
			return candidate.ActionCost < current.ActionCost;
		return string.CompareOrdinal(candidate.SortKey, current.SortKey) < 0;
	}

	private static int Distance(Combatant first, Combatant second)
	{
		return Distance(first.X, first.Y, second.X, second.Y);
	}

	private static int Distance(int x1, int y1, int x2, int y2)
	{
		return Math.Abs(x1 - x2) + Math.Abs(y1 - y2);
	}

	private sealed record AiActionOption(
		CombatAbilityDefinition Ability,
		CombatAttack Attack,
		Combatant Target,
		int Weight,
		int ActionCost,
		string SortKey);
}
