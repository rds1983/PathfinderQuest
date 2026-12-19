namespace PathfinderQuest.Model;

public static class SceneTriggerMatcher
{
	public static ScriptedSceneDefinition FindNextScene(
		IReadOnlyList<ScriptedSceneDefinition> scenes,
		StoryState storyState,
		QuestLog questLog,
		SceneTriggerKind triggerKind,
		GameMap map = null,
		QuestDefinition quest = null)
	{
		ArgumentNullException.ThrowIfNull(scenes);
		ArgumentNullException.ThrowIfNull(storyState);

		foreach (var scene in scenes)
		{
			if (scene.Trigger.Kind != triggerKind)
				continue;
			if (triggerKind == SceneTriggerKind.MapEntered
				&& !ReferenceEquals(scene.Trigger.Map, map)
				&& !string.Equals(scene.Trigger.MapId, map?.Id, StringComparison.Ordinal))
				continue;
			if (triggerKind == SceneTriggerKind.QuestCompleted
				&& !ReferenceEquals(scene.Trigger.Quest, quest)
				&& !string.Equals(scene.Trigger.QuestId, quest?.Id, StringComparison.Ordinal))
				continue;
			if (triggerKind == SceneTriggerKind.QuestCompleted
				&& (questLog is null || quest is null || !questLog.IsCompleted(quest)))
				continue;
			if (scene.OneShot && storyState.HasPlayedScene(scene.Id))
				continue;
			if (!storyState.AreConditionsMet(scene.Conditions, questLog))
				continue;
			return scene;
		}

		return null;
	}
}
