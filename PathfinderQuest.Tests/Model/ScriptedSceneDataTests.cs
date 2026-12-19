using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class ScriptedSceneDataTests
{
	[Fact]
	public void Load_ShippedChapter1IntroScene_LoadsWithNarrationDialogueAndFlagStep()
	{
		var data = LoadData();

		var intro = Assert.Single(data.Scripts, scene => scene.Id == "chapter1-intro");
		Assert.Equal(SceneTriggerKind.NewGame, intro.Trigger.Kind);
		Assert.True(intro.OneShot);
		Assert.Empty(intro.Conditions);
		Assert.Equal(new[]
		{
			SceneStepKind.Narration,
			SceneStepKind.Narration,
			SceneStepKind.Dialogue,
			SceneStepKind.Dialogue,
			SceneStepKind.Dialogue,
			SceneStepKind.Narration,
			SceneStepKind.SetFlag
		}, intro.Steps.Select(step => step.Kind));
		var dialogue = intro.Steps[2];
		Assert.Equal("Elder Marlow", dialogue.Speaker);
		Assert.Equal("portrait-elder", dialogue.PortraitId);
		Assert.False(string.IsNullOrWhiteSpace(dialogue.Text));
		Assert.Contains("adventurer", intro.Steps[0].Text, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("Eastmarch", intro.Steps[0].Text, StringComparison.OrdinalIgnoreCase);
		Assert.Equal("chapter1-intro-seen", intro.Steps[^1].FlagId);
		Assert.True(intro.Steps[^1].FlagValue);
	}

	[Fact]
	public void EnsureValid_RejectsMissingStepFieldsAndTriggerReferences()
	{
		var missingText = new ScriptedSceneDefinition
		{
			Id = "bad-narration",
			Name = "Bad Narration",
			Trigger = new SceneTriggerDefinition { Kind = SceneTriggerKind.NewGame },
			Steps = new[] { new SceneStepDefinition { Kind = SceneStepKind.Narration, Text = " " } }
		};
		Assert.Throws<InvalidDataException>(() => missingText.EnsureValid());

		var missingPortrait = new ScriptedSceneDefinition
		{
			Id = "bad-dialogue",
			Name = "Bad Dialogue",
			Trigger = new SceneTriggerDefinition { Kind = SceneTriggerKind.Manual },
			Steps = new[] { new SceneStepDefinition { Kind = SceneStepKind.Dialogue, Speaker = "Elder", PortraitId = "", Text = "Hello." } }
		};
		Assert.Throws<InvalidDataException>(() => missingPortrait.EnsureValid());

		var missingFlag = new ScriptedSceneDefinition
		{
			Id = "bad-flag",
			Name = "Bad Flag",
			Trigger = new SceneTriggerDefinition { Kind = SceneTriggerKind.Manual },
			Steps = new[] { new SceneStepDefinition { Kind = SceneStepKind.SetFlag, FlagId = "" } }
		};
		Assert.Throws<InvalidDataException>(() => missingFlag.EnsureValid());

		var missingQuest = new ScriptedSceneDefinition
		{
			Id = "bad-quest",
			Name = "Bad Quest",
			Trigger = new SceneTriggerDefinition { Kind = SceneTriggerKind.Manual },
			Steps = new[] { new SceneStepDefinition { Kind = SceneStepKind.StartQuest, QuestId = "" } }
		};
		Assert.Throws<InvalidDataException>(() => missingQuest.EnsureValid());

		var missingTriggerRef = new ScriptedSceneDefinition
		{
			Id = "bad-trigger",
			Name = "Bad Trigger",
			Trigger = new SceneTriggerDefinition { Kind = SceneTriggerKind.MapEntered, MapId = "" },
			Steps = new[] { new SceneStepDefinition { Kind = SceneStepKind.Narration, Text = "Hello." } }
		};
		Assert.Throws<InvalidDataException>(() => missingTriggerRef.EnsureValid());
	}

	[Fact]
	public void Load_ResolvesTriggerConditionAndStepReferences()
	{
		using var scope = CreateCopiedRoot();
		var root = scope.Root;
		File.WriteAllText(Path.Combine(root, "Scripts", "reference-scene.json"), """
		{
			"id": "reference-scene",
			"name": "Reference Scene",
			"oneShot": false,
			"trigger": { "kind": "mapEntered", "mapId": "millbrook" },
			"conditions": [
				{ "kind": "flag", "flagId": "chapter1-intro-seen", "flagValue": true },
				{ "kind": "questCompleted", "questId": "trouble-in-the-wilds" },
				{ "kind": "questActive", "questId": "temple-blessing" }
			],
			"steps": [
				{ "kind": "startQuest", "questId": "the-dimming-light" },
				{ "kind": "completeQuest", "questId": "trouble-in-the-wilds" },
				{ "kind": "setFlag", "flagId": "reference-flag", "flagValue": false }
			]
		}
		""");
		var data = GameDataLoader.Load(new JsonDataLoader(root));
		var scene = data.Scripts.Single(candidate => candidate.Id == "reference-scene");
		Assert.False(scene.OneShot);
		Assert.Same(data.Maps.Single(map => map.Id == "millbrook"), scene.Trigger.Map);
		Assert.Same(data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds"), scene.Conditions[1].Quest);
		Assert.Same(data.Quests.Single(quest => quest.Id == "temple-blessing"), scene.Conditions[2].Quest);
		Assert.Same(data.Quests.Single(quest => quest.Id == "the-dimming-light"), scene.Steps[0].Quest);
		Assert.Same(data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds"), scene.Steps[1].Quest);
		Assert.False(scene.Steps[2].FlagValue);
	}

	[Fact]
	public void Load_RejectsUnknownSceneReferencesAndDuplicateSceneIds()
	{
		var mapError = AssertLoadFails(root =>
		{
			File.WriteAllText(Path.Combine(root, "Scripts", "bad-map.json"), """
			{
				"id": "bad-map",
				"name": "Bad Map",
				"trigger": { "kind": "mapEntered", "mapId": "missing-map" },
				"steps": [{ "kind": "narration", "text": "..." }]
			}
			""");
		});
		Assert.Contains("unknown trigger map", mapError.Message);

		var questError = AssertLoadFails(root =>
		{
			File.WriteAllText(Path.Combine(root, "Scripts", "bad-quest.json"), """
			{
				"id": "bad-quest",
				"name": "Bad Quest",
				"trigger": { "kind": "manual" },
				"steps": [{ "kind": "startQuest", "questId": "missing-quest" }]
			}
			""");
		});
		Assert.Contains("unknown quest", questError.Message);

		var duplicateError = AssertLoadFails(root =>
		{
			File.WriteAllText(Path.Combine(root, "Scripts", "duplicate.json"), """
			{
				"id": "chapter1-intro",
				"name": "Duplicate",
				"trigger": { "kind": "manual" },
				"steps": [{ "kind": "narration", "text": "..." }]
			}
			""");
		});
		Assert.Contains("Duplicate scripted scene id", duplicateError.Message);
	}

	private static string JsonRoot => Path.Combine(AppContext.BaseDirectory, "Assets", "Json");

	private static GameData LoadData()
	{
		return GameDataLoader.Load(new JsonDataLoader(JsonRoot));
	}

	private static InvalidDataException AssertLoadFails(Action<string> mutate)
	{
		using var scope = CreateCopiedRoot();
		mutate(scope.Root);
		return Assert.Throws<InvalidDataException>(() => GameDataLoader.Load(new JsonDataLoader(scope.Root)));
	}

	private static TemporaryJsonRoot CreateCopiedRoot()
	{
		var root = Path.Combine(Path.GetTempPath(), "PathfinderQuestSceneTests", Guid.NewGuid().ToString("N"));
		CopyDirectory(JsonRoot, root);
		return new TemporaryJsonRoot(root);
	}

	private static void CopyDirectory(string source, string destination)
	{
		Directory.CreateDirectory(destination);
		foreach (var file in Directory.EnumerateFiles(source))
			File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
		foreach (var directory in Directory.EnumerateDirectories(source))
			CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
	}

	private sealed class TemporaryJsonRoot : IDisposable
	{
		public TemporaryJsonRoot(string root)
		{
			Root = root;
		}

		public string Root { get; }

		public void Dispose()
		{
			if (Directory.Exists(Root))
				Directory.Delete(Root, recursive: true);
		}
	}
}
