namespace PathfinderQuest.Model;

public enum EnemyKnowledgeLevel
{
	Rough,
	Partial,
	Accurate
}

public sealed record EnemyKnowledge(string Enemies, string Danger, EnemyKnowledgeLevel Level);

public static class EncounterKnowledge
{
	public const int PartialThreshold = 3;
	public const int AccurateThreshold = 6;

	public static EnemyKnowledge Describe(EncounterDefinition encounter, int loreBonus)
	{
		ArgumentNullException.ThrowIfNull(encounter);

		var danger = encounter.Danger.ToString();
		if (loreBonus >= AccurateThreshold)
		{
			var entries = encounter.Enemies.Select(enemy =>
				enemy.Count > 1 ? $"{enemy.Count}x {enemy.Name}" : enemy.Name);
			return new EnemyKnowledge(string.Join(", ", entries), danger, EnemyKnowledgeLevel.Accurate);
		}

		if (loreBonus >= PartialThreshold)
		{
			var names = encounter.Enemies
				.Select(enemy => enemy.Name)
				.Distinct(StringComparer.Ordinal);
			return new EnemyKnowledge(string.Join(", ", names), danger, EnemyKnowledgeLevel.Partial);
		}

		var total = encounter.Enemies.Sum(enemy => enemy.Count);
		return new EnemyKnowledge($"Unknown creatures (about {total} enemies)", danger, EnemyKnowledgeLevel.Rough);
	}

	public static string FormatTooltip(EncounterDefinition encounter, int loreBonus)
	{
		var knowledge = Describe(encounter, loreBonus);
		var quality = knowledge.Level switch
		{
			EnemyKnowledgeLevel.Rough => "rough estimate",
			EnemyKnowledgeLevel.Partial => "partial knowledge",
			_ => "accurate knowledge"
		};
		var danger = knowledge.Level == EnemyKnowledgeLevel.Rough
			? $"{knowledge.Danger} (estimated)"
			: knowledge.Danger;
		var bonus = loreBonus >= 0 ? $"+{loreBonus}" : loreBonus.ToString();
		return $"{encounter.Name}\nEnemies: {knowledge.Enemies}\nDanger: {danger}\n{encounter.LoreSkill} {bonus} ({quality})";
	}
}
