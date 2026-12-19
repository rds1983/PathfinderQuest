namespace PathfinderQuest.Model;

public enum CombatTeam
{
	Party,
	Enemies
}

public enum CombatOutcome
{
	Ongoing,
	Victory,
	Defeat,
	Retreated
}

public enum CombatCondition
{
	FlatFooted,
	Frightened,
	Prone,
	Sickened,
	Stunned,
	Wounded,
	Clumsy,
	Enfeebled
}

public enum CombatSave
{
	Fortitude,
	Reflex,
	Will
}

public enum CombatDegreeOfSuccess
{
	CriticalFailure,
	Failure,
	Success,
	CriticalSuccess
}

public sealed record CombatCheckResult(int Roll, int Total, int DC, CombatDegreeOfSuccess Degree);

public sealed record CombatStrikeResult(
	Combatant Attacker,
	Combatant Target,
	CombatAttack Attack,
	CombatCheckResult Check,
	int Damage,
	bool TargetDefeated);

public sealed record CombatAbilityResult(
	Combatant Caster,
	CombatAbilityDefinition Ability,
	Combatant Target,
	CombatCheckResult Check,
	int Damage,
	int Healing,
	CombatCondition[] AppliedConditions,
	bool TargetDefeated);

public enum EnemyAiActionKind
{
	Move,
	Strike,
	Ability
}

public sealed record EnemyAiAction(
	EnemyAiActionKind Kind,
	Combatant Actor,
	int FromX,
	int FromY,
	int ToX,
	int ToY,
	CombatStrikeResult Strike,
	CombatAbilityResult Ability);
