namespace PathfinderQuest.Model;

public sealed record QuestGiverResponse(string Text);

public static class QuestGiverDialogueResolver
{
	public static QuestGiverResponse Resolve(
		GameMap map,
		MapNpc npc,
		QuestLog questLog,
		IReadOnlyList<QuestDefinition> completedQuests = null)
	{
		if (map is null || npc is null || questLog is null)
			return null;

		if (completedQuests is not null)
		{
			var completedNow = completedQuests.FirstOrDefault(quest => IsGiver(quest, map, npc));
			if (completedNow is not null && !string.IsNullOrWhiteSpace(completedNow.GiverCompletedLine))
				return new QuestGiverResponse(completedNow.GiverCompletedLine);
		}

		var active = questLog.ActiveQuests.LastOrDefault(quest => IsGiver(quest, map, npc));
		if (active is not null)
		{
			var objective = questLog.GetCurrentObjective(active);
			if (objective is not null)
			{
				if (!string.IsNullOrWhiteSpace(objective.GiverLine))
					return new QuestGiverResponse(objective.GiverLine);

				return new QuestGiverResponse($"How goes the task? {objective.Description}");
			}
		}

		var completed = questLog.CompletedQuests.LastOrDefault(quest => IsGiver(quest, map, npc));
		if (completed is not null)
		{
			if (!string.IsNullOrWhiteSpace(completed.GiverIdleLine))
				return new QuestGiverResponse(completed.GiverIdleLine);
			if (!string.IsNullOrWhiteSpace(completed.GiverCompletedLine))
				return new QuestGiverResponse(completed.GiverCompletedLine);
		}

		return null;
	}

	private static bool IsGiver(QuestDefinition quest, GameMap map, MapNpc npc)
	{
		return quest is not null
			&& ReferenceEquals(quest.GiverMap, map)
			&& ReferenceEquals(quest.GiverNpc, npc);
	}
}
