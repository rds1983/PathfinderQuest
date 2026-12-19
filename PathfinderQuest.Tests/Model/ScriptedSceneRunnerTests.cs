using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class ScriptedSceneRunnerTests
{
	[Fact]
	public void Runner_PlaysShippedIntroVisualStepsAndSetsFlagAtEnd()
	{
		var data = LoadData();
		var intro = data.Scripts.Single(scene => scene.Id == "chapter1-intro");
		var state = new StoryState();
		var runner = new ScriptedSceneRunner(intro, state);

		Assert.Equal(6, runner.VisualStepCount);
		Assert.Equal(1, runner.CurrentVisualNumber);
		Assert.Equal(SceneStepKind.Narration, runner.CurrentVisualStep.Kind);
		Assert.False(state.GetFlag("chapter1-intro-seen"));
		Assert.False(state.HasPlayedScene("chapter1-intro"));

		Assert.True(runner.Advance());
		Assert.Equal(2, runner.CurrentVisualNumber);
		Assert.True(runner.Advance());
		Assert.Equal(3, runner.CurrentVisualNumber);
		Assert.Equal(SceneStepKind.Dialogue, runner.CurrentVisualStep.Kind);
		Assert.Equal("Elder Marlow", runner.CurrentVisualStep.Speaker);
		Assert.True(runner.Advance());
		Assert.Equal(4, runner.CurrentVisualNumber);
		Assert.True(runner.Advance());
		Assert.Equal(5, runner.CurrentVisualNumber);
		Assert.True(runner.Advance());
		Assert.Equal(6, runner.CurrentVisualNumber);
		Assert.False(runner.IsComplete);
		Assert.True(runner.Advance());

		Assert.True(runner.IsComplete);
		Assert.Null(runner.CurrentVisualStep);
		Assert.True(state.GetFlag("chapter1-intro-seen"));
		Assert.True(state.HasPlayedScene("chapter1-intro"));
		Assert.False(runner.Advance());
	}

	[Fact]
	public void Runner_ExecutesNonVisualStepsBetweenPagesAndOnSkip()
	{
		var data = LoadData();
		var quest = data.Quests.Single(candidate => candidate.Id == "trouble-in-the-wilds");
		var scene = new ScriptedSceneDefinition
		{
			Id = "runner-test",
			Name = "Runner Test",
			Trigger = new SceneTriggerDefinition { Kind = SceneTriggerKind.Manual },
			Steps = new[]
			{
				new SceneStepDefinition { Kind = SceneStepKind.Narration, Text = "One." },
				new SceneStepDefinition { Kind = SceneStepKind.SetFlag, FlagId = "before-dialogue", FlagValue = true },
				new SceneStepDefinition { Kind = SceneStepKind.Dialogue, Speaker = "Elder", PortraitId = "portrait-elder", Text = "Two." },
				new SceneStepDefinition { Kind = SceneStepKind.StartQuest, QuestId = quest.Id, Quest = quest },
				new SceneStepDefinition { Kind = SceneStepKind.Narration, Text = "Three." },
				new SceneStepDefinition { Kind = SceneStepKind.CompleteQuest, QuestId = quest.Id, Quest = quest }
			}
		};

		var state = new StoryState();
		var questLog = new QuestLog();
		var runner = new ScriptedSceneRunner(scene, state, questLog);

		Assert.Equal(3, runner.VisualStepCount);
		Assert.Equal(SceneStepKind.Narration, runner.CurrentVisualStep.Kind);
		runner.Advance();
		Assert.Equal(SceneStepKind.Dialogue, runner.CurrentVisualStep.Kind);
		Assert.True(state.GetFlag("before-dialogue"));
		Assert.False(questLog.IsActive(quest));
		runner.Advance();
		Assert.Equal(3, runner.CurrentVisualNumber);
		Assert.True(questLog.IsActive(quest));
		runner.Advance();
		Assert.True(runner.IsComplete);
		Assert.True(questLog.IsCompleted(quest));
		Assert.True(state.HasPlayedScene("runner-test"));

		var skipState = new StoryState();
		var skipLog = new QuestLog();
		var skipRunner = new ScriptedSceneRunner(scene, skipState, skipLog);
		skipRunner.SkipToEnd();
		Assert.True(skipRunner.IsComplete);
		Assert.True(skipState.GetFlag("before-dialogue"));
		Assert.True(skipState.HasPlayedScene("runner-test"));
		Assert.True(skipLog.IsCompleted(quest));
	}

	[Fact]
	public void StoryState_RestoreStateRestoresFlagsScenesAndTriggeredHistory()
	{
		var original = new StoryState();
		original.SetFlag("chapter1-intro-seen", true);
		original.MarkScenePlayed("chapter1-intro");
		original.MarkTriggered("overworld:shrine-awakening");

		var restored = new StoryState();
		restored.RestoreState(original.Flags, original.PlayedScenes, original.TriggeredTriggers);

		Assert.True(restored.GetFlag("chapter1-intro-seen"));
		Assert.True(restored.HasPlayedScene("chapter1-intro"));
		Assert.True(restored.HasTriggered("overworld:shrine-awakening"));
		Assert.Equal(original.Flags, restored.Flags);
		Assert.Equal(original.PlayedScenes, restored.PlayedScenes);
		Assert.Equal(original.TriggeredTriggers, restored.TriggeredTriggers);
	}

	[Fact]
	public void SceneTriggerMatcher_FindsOneShotNewGameSceneUntilPlayed()
	{
		var data = LoadData();
		var state = new StoryState();
		var log = new QuestLog();

		var scene = SceneTriggerMatcher.FindNextScene(data.Scripts, state, log, SceneTriggerKind.NewGame);
		Assert.NotNull(scene);
		Assert.Equal("chapter1-intro", scene.Id);

		state.MarkScenePlayed(scene.Id);
		Assert.Null(SceneTriggerMatcher.FindNextScene(data.Scripts, state, log, SceneTriggerKind.NewGame));
	}

	[Fact]
	public void SceneTriggerMatcher_RespectsConditionsAndMapQuestTriggers()
	{
		var data = LoadData();
		var map = data.Maps.Single(candidate => candidate.Id == "millbrook");
		var quest = data.Quests.Single(candidate => candidate.Id == "temple-blessing");
		var scene = new ScriptedSceneDefinition
		{
			Id = "conditional-scene",
			Name = "Conditional",
			OneShot = false,
			Trigger = new SceneTriggerDefinition { Kind = SceneTriggerKind.MapEntered, MapId = map.Id, Map = map },
			Conditions = new[]
			{
				new SceneConditionDefinition { Kind = SceneConditionKind.Flag, FlagId = "ready", FlagValue = true }
			},
			Steps = new[] { new SceneStepDefinition { Kind = SceneStepKind.Narration, Text = "Ready." } }
		};
		var scenes = new[] { scene };
		var state = new StoryState();
		var log = new QuestLog();

		Assert.Null(SceneTriggerMatcher.FindNextScene(scenes, state, log, SceneTriggerKind.MapEntered, map));
		state.SetFlag("ready", true);
		Assert.Same(scene, SceneTriggerMatcher.FindNextScene(scenes, state, log, SceneTriggerKind.MapEntered, map));
		Assert.Null(SceneTriggerMatcher.FindNextScene(scenes, state, log, SceneTriggerKind.MapEntered, data.Maps.Single(candidate => candidate.Id == "first-town")));

		var questScene = new ScriptedSceneDefinition
		{
			Id = "quest-scene",
			Name = "Quest",
			Trigger = new SceneTriggerDefinition { Kind = SceneTriggerKind.QuestCompleted, QuestId = quest.Id, Quest = quest },
			Steps = new[] { new SceneStepDefinition { Kind = SceneStepKind.Narration, Text = "Done." } }
		};
		Assert.Null(SceneTriggerMatcher.FindNextScene(new[] { questScene }, state, log, SceneTriggerKind.QuestCompleted, quest: quest));
		log.StartQuest(quest);
		log.CompleteQuest(quest);
		Assert.Same(questScene, SceneTriggerMatcher.FindNextScene(new[] { questScene }, state, log, SceneTriggerKind.QuestCompleted, quest: quest));
	}

	[Fact]
	public void StoryState_ConditionsCheckFlagsAndQuestStates()
	{
		var data = LoadData();
		var quest = data.Quests.Single(candidate => candidate.Id == "trouble-in-the-wilds");
		var state = new StoryState();
		var log = new QuestLog();
		var activeConditions = new[]
		{
			new SceneConditionDefinition { Kind = SceneConditionKind.Flag, FlagId = "chapter1-intro-seen", FlagValue = true },
			new SceneConditionDefinition { Kind = SceneConditionKind.QuestActive, Quest = quest }
		};
		var completedConditions = new[]
		{
			new SceneConditionDefinition { Kind = SceneConditionKind.Flag, FlagId = "chapter1-intro-seen", FlagValue = true },
			new SceneConditionDefinition { Kind = SceneConditionKind.QuestCompleted, Quest = quest }
		};

		Assert.False(state.AreConditionsMet(activeConditions, log));
		state.SetFlag("chapter1-intro-seen", true);
		log.StartQuest(quest);
		Assert.True(state.AreConditionsMet(activeConditions, log));
		Assert.False(state.AreConditionsMet(completedConditions, log));
		log.CompleteQuest(quest);
		Assert.False(state.AreConditionsMet(activeConditions, log));
		Assert.True(state.AreConditionsMet(completedConditions, log));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}
}
