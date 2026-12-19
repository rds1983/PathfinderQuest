namespace PathfinderQuest.Model;

public sealed class StoryState
{
	private readonly HashSet<string> _flags = new(StringComparer.Ordinal);
	private readonly HashSet<string> _playedScenes = new(StringComparer.Ordinal);

	public IReadOnlyCollection<string> Flags => _flags;
	public IReadOnlyCollection<string> PlayedScenes => _playedScenes;

	public bool GetFlag(string flagId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(flagId);
		return _flags.Contains(flagId);
	}

	public void SetFlag(string flagId, bool value)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(flagId);
		if (value)
			_flags.Add(flagId);
		else
			_flags.Remove(flagId);
	}

	public bool HasPlayedScene(string sceneId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(sceneId);
		return _playedScenes.Contains(sceneId);
	}

	public void MarkScenePlayed(string sceneId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(sceneId);
		_playedScenes.Add(sceneId);
	}

	public void RestoreState(IEnumerable<string> flags, IEnumerable<string> playedScenes)
	{
		_flags.Clear();
		_playedScenes.Clear();
		if (flags is not null)
		{
			foreach (var flag in flags)
			{
				if (!string.IsNullOrWhiteSpace(flag))
					_flags.Add(flag);
			}
		}
		if (playedScenes is not null)
		{
			foreach (var sceneId in playedScenes)
			{
				if (!string.IsNullOrWhiteSpace(sceneId))
					_playedScenes.Add(sceneId);
			}
		}
	}

	public bool AreConditionsMet(IReadOnlyList<SceneConditionDefinition> conditions, QuestLog questLog = null)
	{
		if (conditions is null)
			return true;
		foreach (var condition in conditions)
		{
			if (condition is null)
				return false;
			switch (condition.Kind)
			{
				case SceneConditionKind.Flag:
					if (GetFlag(condition.FlagId) != condition.FlagValue)
						return false;
					break;
				case SceneConditionKind.QuestCompleted:
					if (questLog is null || condition.Quest is null || !questLog.IsCompleted(condition.Quest))
						return false;
					break;
				case SceneConditionKind.QuestActive:
					if (questLog is null || condition.Quest is null || !questLog.IsActive(condition.Quest))
						return false;
					break;
				default:
					return false;
			}
		}
		return true;
	}
}
