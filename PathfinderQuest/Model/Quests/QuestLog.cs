namespace PathfinderQuest.Model;

public sealed class QuestLog
{
	private readonly List<QuestDefinition> _active = new();
	private readonly List<QuestDefinition> _completed = new();
	private readonly Dictionary<string, int> _completedObjectiveCounts = new(StringComparer.Ordinal);
	private readonly List<string> _pendingNotifications = new();

	public IReadOnlyList<QuestDefinition> ActiveQuests => _active;
	public IReadOnlyList<QuestDefinition> CompletedQuests => _completed;

	public IReadOnlyList<string> DrainNotifications()
	{
		var result = _pendingNotifications.ToArray();
		_pendingNotifications.Clear();
		return result;
	}

	public bool StartQuest(QuestDefinition quest)
	{
		ArgumentNullException.ThrowIfNull(quest);
		if (_completed.Contains(quest) || _active.Contains(quest))
			return false;

		_active.Add(quest);
		_completedObjectiveCounts[quest.Id] = 0;
		_pendingNotifications.Add($"'{quest.Name}' started");
		return true;
	}

	public bool CompleteQuest(QuestDefinition quest)
	{
		ArgumentNullException.ThrowIfNull(quest);
		if (_completed.Contains(quest))
			return false;

		_active.Remove(quest);
		_completed.Add(quest);
		_completedObjectiveCounts[quest.Id] = quest.Objectives.Length;
		_pendingNotifications.Add($"'{quest.Name}' finished");
		UnlockFollowUps(quest);
		return true;
	}

	public void RestoreQuest(QuestDefinition quest, int completedObjectives, bool isCompleted)
	{
		ArgumentNullException.ThrowIfNull(quest);
		if (completedObjectives < 0 || completedObjectives > quest.Objectives.Length)
			throw new ArgumentOutOfRangeException(nameof(completedObjectives));
		if (_completed.Contains(quest) || _active.Contains(quest))
			return;

		if (isCompleted)
		{
			_completed.Add(quest);
			_completedObjectiveCounts[quest.Id] = quest.Objectives.Length;
		}
		else
		{
			_active.Add(quest);
			_completedObjectiveCounts[quest.Id] = Math.Min(completedObjectives, Math.Max(0, quest.Objectives.Length - 1));
		}
	}

	public bool IsActive(QuestDefinition quest)
	{
		ArgumentNullException.ThrowIfNull(quest);
		return _active.Contains(quest);
	}

	public bool IsCompleted(QuestDefinition quest)
	{
		ArgumentNullException.ThrowIfNull(quest);
		return _completed.Contains(quest);
	}

	public int GetCompletedObjectiveCount(QuestDefinition quest)
	{
		ArgumentNullException.ThrowIfNull(quest);
		return _completedObjectiveCounts.TryGetValue(quest.Id, out var count) ? count : 0;
	}

	public QuestObjective GetCurrentObjective(QuestDefinition quest)
	{
		ArgumentNullException.ThrowIfNull(quest);
		var completed = GetCompletedObjectiveCount(quest);
		return completed < quest.Objectives.Length ? quest.Objectives[completed] : null;
	}

	public IReadOnlyList<string> NotifyMapEntered(GameMap map)
	{
		var updates = new List<string>();
		if (map is null)
			return updates;

		foreach (var quest in _active.ToArray())
		{
			var objective = GetCurrentObjective(quest);
			if (objective is not null
				&& objective.Type == QuestObjectiveType.VisitMap
				&& ReferenceEquals(objective.TargetMap, map))
			{
				Advance(quest, objective, updates);
			}
		}

		return updates;
	}

	public IReadOnlyList<string> NotifyEncounterConfronted(EncounterDefinition encounter)
	{
		var updates = new List<string>();
		if (encounter is null)
			return updates;

		foreach (var quest in _active.ToArray())
		{
			var objective = GetCurrentObjective(quest);
			if (objective is not null
				&& objective.Type == QuestObjectiveType.ConfrontEncounter
				&& ReferenceEquals(objective.TargetEncounter, encounter))
			{
				Advance(quest, objective, updates);
			}
		}

		return updates;
	}

	public IReadOnlyList<string> NotifyNpcTalked(GameMap map, MapNpc npc)
	{
		var updates = new List<string>();
		if (map is null || npc is null)
			return updates;

		foreach (var quest in _active.ToArray())
		{
			var objective = GetCurrentObjective(quest);
			if (objective is not null
				&& objective.Type == QuestObjectiveType.TalkToNpc
				&& ReferenceEquals(objective.TargetMap, map)
				&& ReferenceEquals(objective.TargetNpc, npc))
			{
				Advance(quest, objective, updates);
			}
		}

		return updates;
	}

	public IReadOnlyList<string> NotifyPointOfInterestInspected(GameMap map, MapPointOfInterest poi)
	{
		var updates = new List<string>();
		if (map is null || poi is null)
			return updates;

		foreach (var quest in _active.ToArray())
		{
			var objective = GetCurrentObjective(quest);
			if (objective is not null
				&& objective.Type == QuestObjectiveType.InspectPointOfInterest
				&& ReferenceEquals(objective.TargetMap, map)
				&& ReferenceEquals(objective.TargetPointOfInterest, poi))
			{
				Advance(quest, objective, updates);
			}
		}

		return updates;
	}

	private void Advance(QuestDefinition quest, QuestObjective objective, List<string> updates)
	{
		var completedCount = GetCompletedObjectiveCount(quest) + 1;
		_completedObjectiveCounts[quest.Id] = completedCount;
		updates.Add($"Objective complete: {objective.Description}");

		if (completedCount >= quest.Objectives.Length)
		{
			_active.Remove(quest);
			_completed.Add(quest);
			updates.Add($"Quest complete: {quest.Name}");
			_pendingNotifications.Add($"'{quest.Name}' finished");
			UnlockFollowUps(quest);
		}
		else
		{
			_pendingNotifications.Add($"'{objective.Description.TrimEnd('.')}' finished");
		}
	}

	private void UnlockFollowUps(QuestDefinition quest)
	{
		foreach (var followUp in quest.Unlocks ?? Array.Empty<QuestDefinition>())
			StartQuest(followUp);
	}
}
