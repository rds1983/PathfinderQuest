namespace PathfinderQuest.Model;

public sealed class QuestEntry
{
	public QuestDefinition Quest { get; }
	public int CompletedObjectives { get; }
	public bool IsCompleted { get; }

	public QuestEntry(QuestDefinition quest, int completedObjectives, bool isCompleted)
	{
		ArgumentNullException.ThrowIfNull(quest);
		if (completedObjectives < 0 || completedObjectives > quest.Objectives.Length)
			throw new ArgumentOutOfRangeException(nameof(completedObjectives));

		Quest = quest;
		CompletedObjectives = completedObjectives;
		IsCompleted = isCompleted;
	}
}
