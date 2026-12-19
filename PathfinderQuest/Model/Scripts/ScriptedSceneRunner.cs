namespace PathfinderQuest.Model;

public sealed class ScriptedSceneRunner
{
	private readonly ScriptedSceneDefinition _scene;
	private readonly StoryState _storyState;
	private readonly QuestLog _questLog;
	private readonly int _visualStepCount;
	private int _nextStepIndex;
	private int _currentVisualNumber;

	public SceneStepDefinition CurrentVisualStep { get; private set; }
	public bool IsComplete { get; private set; }
	public int VisualStepCount => _visualStepCount;
	public int CurrentVisualNumber => CurrentVisualStep is null ? 0 : _currentVisualNumber;

	public ScriptedSceneRunner(ScriptedSceneDefinition scene, StoryState storyState = null, QuestLog questLog = null)
	{
		ArgumentNullException.ThrowIfNull(scene);
		_scene = scene;
		_storyState = storyState;
		_questLog = questLog;
		_visualStepCount = scene.Steps.Count(step => step.Kind == SceneStepKind.Narration || step.Kind == SceneStepKind.Dialogue);
		AdvanceToNextVisual();
	}

	public bool Advance()
	{
		if (IsComplete || CurrentVisualStep is null)
			return false;

		CurrentVisualStep = null;
		AdvanceToNextVisual();
		return true;
	}

	public void SkipToEnd()
	{
		if (IsComplete)
			return;

		CurrentVisualStep = null;
		while (_nextStepIndex < _scene.Steps.Length)
			ExecuteStep(_scene.Steps[_nextStepIndex++]);
		MarkComplete();
	}

	private void AdvanceToNextVisual()
	{
		while (_nextStepIndex < _scene.Steps.Length)
		{
			var step = _scene.Steps[_nextStepIndex++];
			if (step.Kind == SceneStepKind.Narration || step.Kind == SceneStepKind.Dialogue)
			{
				_currentVisualNumber++;
				CurrentVisualStep = step;
				return;
			}

			ExecuteStep(step);
		}

		MarkComplete();
	}

	private void ExecuteStep(SceneStepDefinition step)
	{
		switch (step.Kind)
		{
			case SceneStepKind.SetFlag:
				_storyState?.SetFlag(step.FlagId, step.FlagValue);
				break;
			case SceneStepKind.StartQuest:
				if (_questLog is not null && step.Quest is not null)
					_questLog.StartQuest(step.Quest);
				break;
			case SceneStepKind.CompleteQuest:
				if (_questLog is not null && step.Quest is not null)
					_questLog.CompleteQuest(step.Quest);
				break;
		}
	}

	private void MarkComplete()
	{
		IsComplete = true;
		CurrentVisualStep = null;
		_storyState?.MarkScenePlayed(_scene.Id);
	}
}
