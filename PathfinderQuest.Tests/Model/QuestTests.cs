using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class QuestTests
{
	[Fact]
	public void QuestLog_AdvancesSequentialObjectivesAndCompletesQuest()
	{
		var data = LoadData();
		var quest = data.Quests.Single(q => q.Id == "trouble-in-the-wilds");
		var millbrook = data.Maps.Single(m => m.Id == "millbrook");
		var temple = data.Maps.Single(m => m.Id == "millbrook-temple");
		var cave = data.Maps.Single(m => m.Id == "gloomroot-cave");
		var rune = cave.PointsOfInterest.Single(poi => poi.Id == "gloomroot-rune");
		var hearthglen = data.Maps.Single(m => m.Id == "hearthglen");
		var elder = hearthglen.GetNpcAt(10, 6);
		var brood = data.Encounters.Single(e => e.Id == "gloomroot-brood");
		var log = new QuestLog();

		Assert.True(log.StartQuest(quest));
		Assert.True(log.IsActive(quest));
		Assert.Single(log.ActiveQuests);
		Assert.Equal(0, log.GetCompletedObjectiveCount(quest));
		Assert.Equal("reach-millbrook", log.GetCurrentObjective(quest).Id);

		Assert.Empty(log.NotifyMapEntered(hearthglen));
		Assert.Equal(0, log.GetCompletedObjectiveCount(quest));

		var reachUpdates = log.NotifyMapEntered(millbrook);
		Assert.Single(reachUpdates);
		Assert.Contains("Objective complete", reachUpdates[0], StringComparison.Ordinal);
		Assert.Equal(1, log.GetCompletedObjectiveCount(quest));
		Assert.Equal("visit-temple", log.GetCurrentObjective(quest).Id);

		Assert.Empty(log.NotifyMapEntered(cave));
		Assert.NotEmpty(log.NotifyMapEntered(temple));
		Assert.Equal(2, log.GetCompletedObjectiveCount(quest));
		Assert.Equal("confront-brood", log.GetCurrentObjective(quest).Id);

		Assert.Empty(log.NotifyMapEntered(hearthglen));
		var broodUpdates = log.NotifyEncounterConfronted(brood);
		Assert.Single(broodUpdates);
		Assert.Equal(3, log.GetCompletedObjectiveCount(quest));
		Assert.Equal("inspect-rune", log.GetCurrentObjective(quest).Id);

		Assert.NotEmpty(log.NotifyPointOfInterestInspected(cave, rune));
		Assert.Equal(4, log.GetCompletedObjectiveCount(quest));
		Assert.Equal("report-marlow", log.GetCurrentObjective(quest).Id);

		var finalUpdates = log.NotifyNpcTalked(hearthglen, elder);
		Assert.Contains(finalUpdates, update => update.Contains("Quest complete", StringComparison.Ordinal));
		Assert.True(log.IsCompleted(quest));
		Assert.False(log.IsActive(quest));
		Assert.Empty(log.ActiveQuests);
		Assert.Single(log.CompletedQuests);
		Assert.Equal(5, log.GetCompletedObjectiveCount(quest));
		Assert.Null(log.GetCurrentObjective(quest));
	}

	[Fact]
	public void QuestLog_StartQuest_IgnoresDuplicatesAndCompletedQuests()
	{
		var data = LoadData();
		var quest = data.Quests.Single(q => q.Id == "temple-blessing");
		var temple = data.Maps.Single(m => m.Id == "millbrook-temple");
		var log = new QuestLog();

		Assert.True(log.StartQuest(quest));
		Assert.False(log.StartQuest(quest));
		Assert.Single(log.ActiveQuests);

		Assert.NotEmpty(log.NotifyMapEntered(temple));
		Assert.True(log.IsCompleted(quest));
		Assert.False(log.StartQuest(quest));
		Assert.Single(log.CompletedQuests);
	}

	[Fact]
	public void RestoreQuest_PreservesActiveProgressAndCompletedQuests()
	{
		var data = LoadData();
		var trouble = data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds");
		var temple = data.Quests.Single(quest => quest.Id == "temple-blessing");
		var confound = data.Maps.Single(map => map.Id == "millbrook");
		var log = new QuestLog();

		log.RestoreQuest(trouble, 1, isCompleted: false);
		log.RestoreQuest(temple, 1, isCompleted: true);

		Assert.True(log.IsActive(trouble));
		Assert.Equal(1, log.GetCompletedObjectiveCount(trouble));
		Assert.Equal("visit-temple", log.GetCurrentObjective(trouble).Id);
		Assert.True(log.IsCompleted(temple));
		Assert.False(log.IsActive(temple));
		Assert.Equal(1, log.GetCompletedObjectiveCount(temple));
		Assert.Empty(log.NotifyMapEntered(confound));
	}

	[Fact]
	public void QuestDefinition_EnsureValid_ResolvesTargetsAndRejectsUnknownOnes()
	{
		var data = LoadData();

		var valid = new QuestDefinition
		{
			Id = "test",
			Name = "Test Quest",
			Description = "Test description.",
			Objectives = new[]
			{
				new QuestObjective
				{
					Id = "visit",
					Description = "Visit Millbrook.",
					Type = QuestObjectiveType.VisitMap,
					TargetMap = new GameMap { Id = "millbrook" }
				},
				new QuestObjective
				{
					Id = "fight",
					Description = "Confront the brood.",
					Type = QuestObjectiveType.ConfrontEncounter,
					TargetEncounter = new EncounterDefinition { Id = "gloomroot-brood" }
				}
			}
		};
		valid.EnsureValid(data.Maps, data.Encounters);
		Assert.Same(data.Maps.Single(m => m.Id == "millbrook"), valid.Objectives[0].TargetMap);
		Assert.Same(data.Encounters.Single(e => e.Id == "gloomroot-brood"), valid.Objectives[1].TargetEncounter);

		var invalid = new QuestDefinition
		{
			Id = "broken",
			Name = "Broken",
			Description = "Broken quest.",
			Objectives = new[]
			{
				new QuestObjective
				{
					Id = "visit",
					Description = "Visit nowhere.",
					Type = QuestObjectiveType.VisitMap,
					TargetMap = new GameMap { Id = "nowhere" }
				},
				new QuestObjective
				{
					Id = "fight",
					Description = "Confront nothing.",
					Type = QuestObjectiveType.ConfrontEncounter,
					TargetEncounter = new EncounterDefinition { Id = "missing" }
				}
			}
		};
		var ex = Assert.Throws<InvalidDataException>(() => invalid.EnsureValid(data.Maps, data.Encounters));
		Assert.Contains("unknown map 'nowhere'", ex.Message, StringComparison.Ordinal);
		Assert.Contains("unknown encounter 'missing'", ex.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void InitialQuest_OnlyTalkWithElderMarlowAutoStartsAndUnlocksTrouble()
	{
		var data = LoadData();
		var autoQuest = Assert.Single(data.Quests, quest => quest.StartAutomatically);
		Assert.Equal("talk-to-elder-marlow", autoQuest.Id);
		Assert.Equal("Talk with Elder Marlow", autoQuest.Name);
		Assert.Equal("trouble-in-the-wilds", Assert.Single(autoQuest.Unlocks).Id);

		var hearthglen = data.Maps.Single(map => map.Id == "hearthglen");
		var objective = Assert.Single(autoQuest.Objectives);
		Assert.Equal(QuestObjectiveType.TalkToNpc, objective.Type);
		Assert.Same(hearthglen, objective.TargetMap);
		Assert.Same(hearthglen.GetNpcAt(10, 6), objective.TargetNpc);
	}

	[Fact]
	public void QuestLog_TalkToNpc_CompletesQuestUnlocksNextAndQueuesNotifications()
	{
		var data = LoadData();
		var talk = data.Quests.Single(quest => quest.Id == "talk-to-elder-marlow");
		var trouble = data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds");
		var hearthglen = data.Maps.Single(map => map.Id == "hearthglen");
		var elder = hearthglen.GetNpcAt(10, 6);
		var stranger = hearthglen.GetNpcAt(6, 8);
		var log = new QuestLog();

		Assert.True(log.StartQuest(talk));
		var started = log.DrainNotifications();
		Assert.Equal(new[] { "'Talk with Elder Marlow' started" }, started);

		Assert.Empty(log.NotifyNpcTalked(hearthglen, stranger));
		Assert.True(log.IsActive(talk));

		var updates = log.NotifyNpcTalked(hearthglen, elder);
		Assert.Contains(updates, update => update.Contains("Quest complete", StringComparison.Ordinal));
		Assert.True(log.IsCompleted(talk));
		Assert.True(log.IsActive(trouble));
		var notifications = log.DrainNotifications();
		Assert.Equal(2, notifications.Count);
		Assert.Contains("'Talk with Elder Marlow' finished", notifications);
		Assert.Contains("'Trouble in the Wilds' started", notifications);
		Assert.Empty(log.DrainNotifications());
	}

	[Fact]
	public void QuestMarkers_GuideToCurrentObjectiveTargetsAcrossMaps()
	{
		var data = LoadData();
		MapResolver.ResolveLinks(data.Maps, data.Encounters, data.Shops, data.Dialogues, data.Items);
		var talk = data.Quests.Single(quest => quest.Id == "talk-to-elder-marlow");
		var hearthglen = data.Maps.Single(map => map.Id == "hearthglen");
		var millbrook = data.Maps.Single(map => map.Id == "millbrook");
		var temple = data.Maps.Single(map => map.Id == "millbrook-temple");
		var cave = data.Maps.Single(map => map.Id == "gloomroot-cave");
		var overworld = data.Maps.Single(map => map.Id == "overworld");
		var elder = hearthglen.GetNpcAt(10, 6);
		var brood = data.Encounters.Single(encounter => encounter.Id == "gloomroot-brood");
		var rune = cave.PointsOfInterest.Single(poi => poi.Id == "gloomroot-rune");
		var log = new QuestLog();

		Assert.True(log.StartQuest(talk));
		var marker = Assert.Single(QuestMarkerResolver.Resolve(hearthglen, log, data.Maps));
		Assert.Equal(QuestMarkerKind.Npc, marker.Kind);
		Assert.Equal("elder", marker.TargetId);
		Assert.Equal((10, 6), (marker.TileX, marker.TileY));

		log.NotifyNpcTalked(hearthglen, elder);
		Assert.Empty(QuestMarkerResolver.Resolve(hearthglen, log, data.Maps));
		Assert.Contains(QuestMarkerResolver.Resolve(overworld, log, data.Maps), m => m.Kind == QuestMarkerKind.Location && m.TargetId == "millbrook");

		log.NotifyMapEntered(millbrook);
		Assert.Contains(QuestMarkerResolver.Resolve(overworld, log, data.Maps), m => m.Kind == QuestMarkerKind.Location && m.TargetId == "millbrook");
		Assert.Empty(QuestMarkerResolver.Resolve(millbrook, log, data.Maps));

		log.NotifyMapEntered(temple);
		Assert.Empty(QuestMarkerResolver.Resolve(temple, log, data.Maps));
		var broodMarker = QuestMarkerResolver.Resolve(cave, log, data.Maps);
		Assert.Contains(broodMarker, m => m.Kind == QuestMarkerKind.Enemy && m.TargetId == "gloomroot-brood");

		log.NotifyEncounterConfronted(brood);
		var runeMarker = Assert.Single(QuestMarkerResolver.Resolve(cave, log, data.Maps));
		Assert.Equal(QuestMarkerKind.PointOfInterest, runeMarker.Kind);
		Assert.Equal("gloomroot-rune", runeMarker.TargetId);
		Assert.Equal((10, 2), (runeMarker.TileX, runeMarker.TileY));

		log.NotifyPointOfInterestInspected(cave, rune);
		Assert.Empty(QuestMarkerResolver.Resolve(cave, log, data.Maps));
		var elderMarker = Assert.Single(QuestMarkerResolver.Resolve(hearthglen, log, data.Maps));
		Assert.Equal(QuestMarkerKind.Npc, elderMarker.Kind);
		Assert.Equal("elder", elderMarker.TargetId);

		log.NotifyNpcTalked(hearthglen, elder);
		Assert.Empty(QuestMarkerResolver.Resolve(hearthglen, log, data.Maps));
	}

	[Fact]
	public void QuestGiverDialogue_ChangesWithProgressAndCompletion()
	{
		var data = LoadData();
		MapResolver.ResolveLinks(data.Maps, data.Encounters, data.Shops, data.Dialogues, data.Items);
		var talk = data.Quests.Single(quest => quest.Id == "talk-to-elder-marlow");
		var trouble = data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds");
		var hearthglen = data.Maps.Single(map => map.Id == "hearthglen");
		var millbrook = data.Maps.Single(map => map.Id == "millbrook");
		var temple = data.Maps.Single(map => map.Id == "millbrook-temple");
		var cave = data.Maps.Single(map => map.Id == "gloomroot-cave");
		var elder = hearthglen.GetNpcAt(10, 6);
		var fisher = hearthglen.GetNpcAt(6, 8);
		var brood = data.Encounters.Single(encounter => encounter.Id == "gloomroot-brood");
		var rune = cave.PointsOfInterest.Single(poi => poi.Id == "gloomroot-rune");
		var log = new QuestLog();

		Assert.Null(QuestGiverDialogueResolver.Resolve(hearthglen, elder, log));
		Assert.True(log.StartQuest(talk));
		log.NotifyNpcTalked(hearthglen, elder);

		Assert.Equal(trouble.Objectives[0].GiverLine, QuestGiverDialogueResolver.Resolve(hearthglen, elder, log).Text);
		log.NotifyMapEntered(millbrook);
		Assert.Equal(trouble.Objectives[1].GiverLine, QuestGiverDialogueResolver.Resolve(hearthglen, elder, log).Text);
		log.NotifyMapEntered(temple);
		Assert.Equal(trouble.Objectives[2].GiverLine, QuestGiverDialogueResolver.Resolve(hearthglen, elder, log).Text);
		log.NotifyEncounterConfronted(brood);
		Assert.Equal(trouble.Objectives[3].GiverLine, QuestGiverDialogueResolver.Resolve(hearthglen, elder, log).Text);
		log.NotifyPointOfInterestInspected(cave, rune);
		Assert.Equal(trouble.Objectives[4].GiverLine, QuestGiverDialogueResolver.Resolve(hearthglen, elder, log).Text);

		log.NotifyNpcTalked(hearthglen, elder);
		Assert.Equal(trouble.GiverCompletedLine, QuestGiverDialogueResolver.Resolve(hearthglen, elder, log, new[] { trouble }).Text);
		Assert.Equal(trouble.GiverIdleLine, QuestGiverDialogueResolver.Resolve(hearthglen, elder, log).Text);
		Assert.Null(QuestGiverDialogueResolver.Resolve(hearthglen, fisher, log));
	}

	[Fact]
	public void QuestDefinition_EnsureValid_ResolvesPointOfInterestTargetAndRejectsUnknown()
	{
		var data = LoadData();
		var cave = data.Maps.Single(map => map.Id == "gloomroot-cave");
		var rune = cave.PointsOfInterest.Single(poi => poi.Id == "gloomroot-rune");

		var valid = new QuestDefinition
		{
			Id = "inspect-rune",
			Name = "Inspect the Rune",
			Description = "Read the rune in Gloomroot Cave.",
			Objectives = new[]
			{
				new QuestObjective
				{
					Id = "inspect",
					Description = "Inspect the Gloomroot Rune.",
					Type = QuestObjectiveType.InspectPointOfInterest,
					TargetMap = new GameMap { Id = "gloomroot-cave" },
					TargetPointOfInterestId = "gloomroot-rune"
				}
			}
		};
		valid.EnsureValid(data.Maps, data.Encounters);
		Assert.Same(cave, valid.Objectives[0].TargetMap);
		Assert.Same(rune, valid.Objectives[0].TargetPointOfInterest);

		var invalid = new QuestDefinition
		{
			Id = "inspect-missing",
			Name = "Inspect Missing",
			Description = "Read a missing POI.",
			Objectives = new[]
			{
				new QuestObjective
				{
					Id = "inspect",
					Description = "Inspect a missing POI.",
					Type = QuestObjectiveType.InspectPointOfInterest,
					TargetMap = new GameMap { Id = "gloomroot-cave" },
					TargetPointOfInterestId = "missing-poi"
				}
			}
		};
		var ex = Assert.Throws<InvalidDataException>(() => invalid.EnsureValid(data.Maps, data.Encounters));
		Assert.Contains("unknown point of interest 'missing-poi'", ex.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void QuestLog_NotifyPointOfInterestInspected_AdvancesOnlyMatchingObjective()
	{
		var data = LoadData();
		var cave = data.Maps.Single(map => map.Id == "gloomroot-cave");
		var rune = cave.PointsOfInterest.Single(poi => poi.Id == "gloomroot-rune");
		var otherPoi = cave.PointsOfInterest.Single(poi => poi.Id == "gloomroot-west-chest");
		var hearthglen = data.Maps.Single(map => map.Id == "hearthglen");
		var noticeBoard = hearthglen.PointsOfInterest.Single();
		var quest = new QuestDefinition
		{
			Id = "inspect-rune",
			Name = "Inspect the Rune",
			Description = "Read the rune in Gloomroot Cave.",
			Objectives = new[]
			{
				new QuestObjective
				{
					Id = "inspect",
					Description = "Inspect the Gloomroot Rune.",
					Type = QuestObjectiveType.InspectPointOfInterest,
					TargetMap = cave,
					TargetPointOfInterestId = rune.Id,
					TargetPointOfInterest = rune
				}
			}
		};
		var log = new QuestLog();
		Assert.True(log.StartQuest(quest));
		log.DrainNotifications();

		Assert.Empty(log.NotifyPointOfInterestInspected(cave, otherPoi));
		Assert.Empty(log.NotifyPointOfInterestInspected(hearthglen, noticeBoard));
		Assert.True(log.IsActive(quest));

		var updates = log.NotifyPointOfInterestInspected(cave, rune);
		Assert.Contains(updates, update => update.Contains("Quest complete", StringComparison.Ordinal));
		Assert.True(log.IsCompleted(quest));
		Assert.Contains("'Inspect the Rune' finished", log.DrainNotifications());
	}

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return GameDataLoader.Load(loader);
	}
}
