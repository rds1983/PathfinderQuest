using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class StoryChapterTests
{
	[Fact]
	public void Chapter2_TheDimmingLight_HasMapsQuestEncounterAndDialogues()
	{
		var data = LoadData();
		MapResolver.ResolveLinks(data.Maps, data.Encounters, data.Shops, data.Dialogues, data.Items);

		var quest = data.Quests.Single(candidate => candidate.Id == "the-dimming-light");
		Assert.False(quest.StartAutomatically);
		Assert.Equal(4, quest.Objectives.Length);

		var overworld = data.Maps.Single(map => map.Id == "overworld");
		var towerLocation = overworld.GetLocationAt(15, 9);
		Assert.NotNull(towerLocation);
		Assert.Equal("old-watchtower", towerLocation.TargetMap.Id);
		var shrineLocation = overworld.GetLocationAt(4, 5);
		Assert.NotNull(shrineLocation);
		Assert.Equal("forgotten-shrine", shrineLocation.TargetMap.Id);

		var tower = data.Maps.Single(map => map.Id == "old-watchtower");
		var towerExit = Assert.Single(tower.Exits);
		Assert.Same(overworld, towerExit.TargetMap);
		var towerEnemy = Assert.Single(tower.Enemies);
		Assert.Equal("westwatch-vigil", towerEnemy.Encounter.Id);
		Assert.Equal(115, towerEnemy.Encounter.Experience);
		Assert.NotNull(tower.GetPointOfInterestAt(7, 1));
		var towerShade = tower.GetNpcAt(11, 5);
		Assert.NotNull(towerShade);
		Assert.Equal("westwatch-ghost", towerShade.DialogueScript.Id);

		var shrine = data.Maps.Single(map => map.Id == "forgotten-shrine");
		var shrineExit = Assert.Single(shrine.Exits);
		Assert.Same(overworld, shrineExit.TargetMap);
		Assert.NotNull(shrine.GetPointOfInterestAt(4, 1));
		var echo = shrine.GetNpcAt(4, 3);
		Assert.NotNull(echo);
		Assert.Equal("shrine-echo", echo.DialogueScript.Id);

		var millbrook = data.Maps.Single(map => map.Id == "millbrook");
		var ysra = millbrook.GetNpcAt(15, 4);
		Assert.NotNull(ysra);
		Assert.Equal("dame-ysra", ysra.DialogueScript.Id);
		Assert.Equal("Dame Ysra", ysra.Name);

		Assert.Contains(data.Dialogues, dialogue => dialogue.Id == "dame-ysra");
		Assert.Contains(data.Dialogues, dialogue => dialogue.Id == "westwatch-ghost");
		Assert.Contains(data.Dialogues, dialogue => dialogue.Id == "shrine-echo");
	}

	[Fact]
	public void Chapter1_MillbrookArrivalSceneStartsTempleBlessingWhenQuestActive()
	{
		var data = LoadData();
		var millbrook = data.Maps.Single(map => map.Id == "millbrook");
		var trouble = data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds");
		var temple = data.Quests.Single(quest => quest.Id == "temple-blessing");
		var scene = data.Scripts.Single(candidate => candidate.Id == "millbrook-arrival");
		var state = new StoryState();
		var log = new QuestLog();

		Assert.Equal(SceneTriggerKind.MapEntered, scene.Trigger.Kind);
		Assert.Same(millbrook, scene.Trigger.Map);
		Assert.Null(SceneTriggerMatcher.FindNextScene(data.Scripts, state, log, SceneTriggerKind.MapEntered, millbrook));

		Assert.True(log.StartQuest(trouble));
		Assert.Same(scene, SceneTriggerMatcher.FindNextScene(data.Scripts, state, log, SceneTriggerKind.MapEntered, millbrook));

		var runner = new ScriptedSceneRunner(scene, state, log);
		Assert.Equal(2, runner.VisualStepCount);
		runner.SkipToEnd();
		Assert.True(runner.IsComplete);
		Assert.True(log.IsActive(temple));
		Assert.Contains("'The Temple's Blessing' started", log.DrainNotifications());
		Assert.True(state.HasPlayedScene("millbrook-arrival"));
		Assert.Null(SceneTriggerMatcher.FindNextScene(data.Scripts, state, log, SceneTriggerKind.MapEntered, millbrook));
	}

	[Fact]
	public void Companions_AreIntroducedAcrossTheJourneyNotAllInFirstTown()
	{
		var data = LoadData();
		var firstTown = data.Maps.Single(map => map.Id == "first-town");
		var millbrook = data.Maps.Single(map => map.Id == "millbrook");
		var shrine = data.Maps.Single(map => map.Id == "forgotten-shrine");

		var firstTownCompanion = Assert.Single(firstTown.Npcs, npc => !string.IsNullOrWhiteSpace(npc.CompanionId));
		Assert.Equal("elowen-dawnlight", firstTownCompanion.CompanionId);
		Assert.DoesNotContain(firstTown.Npcs, npc => npc.CompanionId == "brann-ironfoot" || npc.CompanionId == "pip-quickfingers");

		Assert.Contains(millbrook.Npcs, npc => npc.CompanionId == "brann-ironfoot");
		Assert.Contains(shrine.Npcs, npc => npc.CompanionId == "pip-quickfingers");
		Assert.DoesNotContain(millbrook.Npcs, npc => npc.CompanionId == "pip-quickfingers");

		var allCompanions = data.Maps.SelectMany(map => map.Npcs)
			.Where(npc => !string.IsNullOrWhiteSpace(npc.CompanionId))
			.Select(npc => npc.CompanionId)
			.ToArray();
		Assert.Equal(data.Companions.Count, allCompanions.Length);
		Assert.All(data.Companions, companion => Assert.Contains(companion.Id, allCompanions));
	}

	[Fact]
	public void Chapter2_QuestLog_AdvancesThroughOldWatchtowerShrineAndTemple()
	{
		var data = LoadData();
		var quest = data.Quests.Single(candidate => candidate.Id == "the-dimming-light");
		var tower = data.Maps.Single(map => map.Id == "old-watchtower");
		var shrine = data.Maps.Single(map => map.Id == "forgotten-shrine");
		var temple = data.Maps.Single(map => map.Id == "millbrook-temple");
		var encounter = data.Encounters.Single(candidate => candidate.Id == "westwatch-vigil");
		var log = new QuestLog();

		Assert.True(log.StartQuest(quest));
		Assert.Equal("visit-old-watchtower", log.GetCurrentObjective(quest).Id);

		Assert.NotEmpty(log.NotifyMapEntered(tower));
		var afterTower = log.NotifyEncounterConfronted(encounter);
		Assert.Contains(afterTower, update => update.Contains("Objective complete", StringComparison.Ordinal));
		Assert.Equal("visit-forgotten-shrine", log.GetCurrentObjective(quest).Id);

		Assert.NotEmpty(log.NotifyMapEntered(shrine));
		var finalUpdates = log.NotifyMapEntered(temple);
		Assert.Contains(finalUpdates, update => update.Contains("Quest complete", StringComparison.Ordinal));
		Assert.True(log.IsCompleted(quest));
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}
}
