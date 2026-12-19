using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public enum SceneTriggerKind
{
	NewGame,
	MapEntered,
	QuestCompleted,
	Manual
}

public enum SceneConditionKind
{
	Flag,
	QuestCompleted,
	QuestActive
}

public enum SceneStepKind
{
	Narration,
	Dialogue,
	SetFlag,
	StartQuest,
	CompleteQuest
}

public sealed class SceneTriggerDefinition
{
	public SceneTriggerKind Kind { get; init; } = SceneTriggerKind.Manual;
	public string MapId { get; init; } = string.Empty;
	public string QuestId { get; init; } = string.Empty;

	[JsonIgnore]
	public GameMap Map { get; internal set; }

	[JsonIgnore]
	public QuestDefinition Quest { get; internal set; }

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (!Enum.IsDefined(typeof(SceneTriggerKind), Kind))
			errors.Add("trigger kind must be valid.");
		if (Kind == SceneTriggerKind.MapEntered && string.IsNullOrWhiteSpace(MapId))
			errors.Add("mapEntered trigger requires a non-empty mapId.");
		if (Kind == SceneTriggerKind.QuestCompleted && string.IsNullOrWhiteSpace(QuestId))
			errors.Add("questCompleted trigger requires a non-empty questId.");
		if (errors.Count > 0)
			throw new InvalidDataException($"Scene trigger is invalid: {string.Join(" ", errors)}");
	}
}

public sealed class SceneConditionDefinition
{
	public SceneConditionKind Kind { get; init; } = SceneConditionKind.Flag;
	public string FlagId { get; init; } = string.Empty;
	public bool FlagValue { get; init; } = true;
	public string QuestId { get; init; } = string.Empty;

	[JsonIgnore]
	public QuestDefinition Quest { get; internal set; }

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (!Enum.IsDefined(typeof(SceneConditionKind), Kind))
			errors.Add("condition kind must be valid.");
		if (Kind == SceneConditionKind.Flag && string.IsNullOrWhiteSpace(FlagId))
			errors.Add("flag condition requires a non-empty flagId.");
		if ((Kind == SceneConditionKind.QuestCompleted || Kind == SceneConditionKind.QuestActive) && string.IsNullOrWhiteSpace(QuestId))
			errors.Add($"{Kind} condition requires a non-empty questId.");
		if (errors.Count > 0)
			throw new InvalidDataException($"Scene condition is invalid: {string.Join(" ", errors)}");
	}
}

public sealed class SceneStepDefinition
{
	public SceneStepKind Kind { get; init; } = SceneStepKind.Narration;
	public string Text { get; init; } = string.Empty;
	public string Speaker { get; init; } = string.Empty;
	public string PortraitId { get; init; } = string.Empty;
	public string FlagId { get; init; } = string.Empty;
	public bool FlagValue { get; init; } = true;
	public string QuestId { get; init; } = string.Empty;

	[JsonIgnore]
	public QuestDefinition Quest { get; internal set; }

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (!Enum.IsDefined(typeof(SceneStepKind), Kind))
		{
			errors.Add("step kind must be valid.");
		}
		else
		{
			switch (Kind)
			{
				case SceneStepKind.Narration:
					if (string.IsNullOrWhiteSpace(Text))
						errors.Add("narration step requires non-empty text.");
					break;
				case SceneStepKind.Dialogue:
					if (string.IsNullOrWhiteSpace(Speaker))
						errors.Add("dialogue step requires a non-empty speaker.");
					if (string.IsNullOrWhiteSpace(PortraitId))
						errors.Add("dialogue step requires a non-empty portraitId.");
					if (string.IsNullOrWhiteSpace(Text))
						errors.Add("dialogue step requires non-empty text.");
					break;
				case SceneStepKind.SetFlag:
					if (string.IsNullOrWhiteSpace(FlagId))
						errors.Add("setFlag step requires a non-empty flagId.");
					break;
				case SceneStepKind.StartQuest:
				case SceneStepKind.CompleteQuest:
					if (string.IsNullOrWhiteSpace(QuestId))
						errors.Add($"{Kind} step requires a non-empty questId.");
					break;
			}
		}

		if (errors.Count > 0)
			throw new InvalidDataException($"Scene step is invalid: {string.Join(" ", errors)}");
	}
}

public sealed class ScriptedSceneDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public bool OneShot { get; init; } = true;
	public SceneTriggerDefinition Trigger { get; init; } = new();
	public SceneConditionDefinition[] Conditions { get; init; } = Array.Empty<SceneConditionDefinition>();
	public SceneStepDefinition[] Steps { get; init; } = Array.Empty<SceneStepDefinition>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (Trigger is null)
			errors.Add("trigger is required.");
		if (Conditions is null)
			errors.Add("conditions cannot be null.");
		else
		{
			foreach (var condition in Conditions)
			{
				if (condition is null)
				{
					errors.Add("conditions cannot contain null entries.");
					continue;
				}
				try
				{
					condition.EnsureValid();
				}
				catch (InvalidDataException ex)
				{
					errors.Add(ex.Message);
				}
			}
		}

		if (Steps is null || Steps.Length == 0)
		{
			errors.Add("steps must contain at least one step.");
		}
		else
		{
			for (var i = 0; i < Steps.Length; i++)
			{
				var step = Steps[i];
				if (step is null)
				{
					errors.Add($"step {i + 1} cannot be null.");
					continue;
				}
				try
				{
					step.EnsureValid();
				}
				catch (InvalidDataException ex)
				{
					errors.Add($"step {i + 1}: {ex.Message}");
				}
			}
		}

		if (Trigger is not null)
		{
			try
			{
				Trigger.EnsureValid();
			}
			catch (InvalidDataException ex)
			{
				errors.Add(ex.Message);
			}
		}

		if (errors.Count > 0)
			throw new InvalidDataException($"Scripted scene '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}
