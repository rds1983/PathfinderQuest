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
		Assert.Equal("westwatch", towerLocation.TargetMap.Id);
		var shrineLocation = overworld.GetLocationAt(4, 5);
		Assert.NotNull(shrineLocation);
		Assert.Equal("shrine-of-the-first-vow", shrineLocation.TargetMap.Id);

		var tower = data.Maps.Single(map => map.Id == "westwatch");
		var towerExit = Assert.Single(tower.Exits);
		Assert.Same(overworld, towerExit.TargetMap);
		var towerEnemy = Assert.Single(tower.Enemies);
		Assert.Equal("westwatch-vigil", towerEnemy.Encounter.Id);
		Assert.Equal(115, towerEnemy.Encounter.Experience);
		Assert.NotNull(tower.GetPointOfInterestAt(7, 1));
		var towerShade = tower.GetNpcAt(11, 5);
		Assert.NotNull(towerShade);
		Assert.Equal("westwatch-ghost", towerShade.DialogueScript.Id);

		var shrine = data.Maps.Single(map => map.Id == "shrine-of-the-first-vow");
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
	public void Chapter1_CompanionJoinBeats_TieStoryDialogueToPlacementAndRecruitment()
	{
		var data = LoadData();
		MapResolver.ResolveLinks(data.Maps, data.Encounters, data.Shops, data.Dialogues, data.Items);
		var hearthglen = data.Maps.Single(map => map.Id == "hearthglen");
		var millbrook = data.Maps.Single(map => map.Id == "millbrook");
		var elowenNpc = Assert.Single(hearthglen.Npcs, npc => npc.CompanionId == "elowen-dawnlight");
		var brannNpc = Assert.Single(millbrook.Npcs, npc => npc.CompanionId == "brann-ironfoot");
		var elowen = data.Companions.Single(companion => companion.Id == "elowen-dawnlight");
		var brann = data.Companions.Single(companion => companion.Id == "brann-ironfoot");

		Assert.NotNull(elowenNpc.DialogueScript);
		Assert.Equal("elowen-dawnlight", elowenNpc.DialogueScript.Id);
		Assert.All(elowenNpc.DialogueScript.Lines, line =>
		{
			Assert.Equal("Elowen Dawnlight", line.Speaker);
			Assert.Equal("portrait-cleric", line.PortraitId);
		});
		Assert.Contains(elowenNpc.DialogueScript.Lines, line => line.Text.Contains("Millbrook", StringComparison.Ordinal));
		Assert.Contains(elowenNpc.DialogueScript.Lines, line => line.Text.Contains("Gloomroot Cave", StringComparison.Ordinal));
		Assert.Equal(elowen.RecruitDialogue, elowenNpc.DialogueScript.Lines[^1].Text);

		Assert.NotNull(brannNpc.DialogueScript);
		Assert.Equal("brann-ironfoot", brannNpc.DialogueScript.Id);
		Assert.All(brannNpc.DialogueScript.Lines, line =>
		{
			Assert.Equal("Brann Ironfoot", line.Speaker);
			Assert.Equal("portrait-fighter", line.PortraitId);
		});
		Assert.Contains(brannNpc.DialogueScript.Lines, line => line.Text.Contains("Ironhold", StringComparison.Ordinal));
		Assert.Contains(brannNpc.DialogueScript.Lines, line => line.Text.Contains("Gloomroot Cave", StringComparison.Ordinal));
		Assert.Equal(brann.RecruitDialogue, brannNpc.DialogueScript.Lines[^1].Text);

		var party = new Party(data.Settings.MaxPartySize);
		party.AddHero(CreateCharacter(data, data.Companions[0].Name));
		Assert.True(party.TryRecruit(elowen.Character, elowen.Id));
		Assert.True(party.TryRecruit(brann.Character, brann.Id));
		Assert.Equal(new[] { "elowen-dawnlight", "brann-ironfoot" }, party.CompanionIds);
		Assert.Equal(3, party.Members.Count);
		Assert.False(party.IsFull);
		Assert.False(party.TryRecruit(elowen.Character, elowen.Id));
	}

	[Fact]
	public void Chapter1_HalflingCultureAndNamesArePresentInTheOpening()
	{
		var data = LoadData();
		var intro = data.Scripts.Single(scene => scene.Id == "chapter1-intro");
		Assert.Contains(intro.Steps, step => step.Text != null && step.Text.Contains("halfling", StringComparison.OrdinalIgnoreCase));
		var elder = data.Dialogues.Single(dialogue => dialogue.Id == "elder-marlow");
		Assert.Contains(elder.Lines, line => line.Text.Contains("halfling", StringComparison.OrdinalIgnoreCase));
		var arrival = data.Scripts.Single(scene => scene.Id == "millbrook-arrival");
		Assert.Contains(arrival.Steps, step => step.Text != null && step.Text.Contains("halfling", StringComparison.OrdinalIgnoreCase));

		var hearthglen = data.Maps.Single(map => map.Id == "hearthglen");
		var millbrook = data.Maps.Single(map => map.Id == "millbrook");
		var hearthglenNames = hearthglen.Npcs.Select(npc => npc.Name).ToArray();
		Assert.Contains("Mira Tansy", hearthglenNames);
		Assert.Contains("Tomas Burrows", hearthglenNames);
		Assert.Contains("Fisher Barley", hearthglenNames);
		var millbrookNames = millbrook.Npcs.Select(npc => npc.Name).ToArray();
		Assert.Contains("Marla Oatley", millbrookNames);
		Assert.Contains("Wren Oatley", millbrookNames);
		Assert.Contains("Tobin Bramble", millbrookNames);
		Assert.Equal("Bree Thistlewick", data.Maps.Single(map => map.Id == "hearthglen-shop").Npcs.Single().Name);
		Assert.Equal("Rowan Puddifoot", data.Maps.Single(map => map.Id == "hearthglen-inn").Npcs.Single().Name);
		Assert.Equal("Tessa Copperkettle", data.Maps.Single(map => map.Id == "millbrook-inn").Npcs.Single().Name);
		Assert.Equal("Hob Millworth", data.Maps.Single(map => map.Id == "millbrook-house").Npcs.Single().Name);
	}

	[Fact]
	public void Companions_AreIntroducedAcrossTheJourneyNotAllInHearthglen()
	{
		var data = LoadData();
		var hearthglen = data.Maps.Single(map => map.Id == "hearthglen");
		var millbrook = data.Maps.Single(map => map.Id == "millbrook");
		var shrine = data.Maps.Single(map => map.Id == "shrine-of-the-first-vow");

		var hearthglenCompanion = Assert.Single(hearthglen.Npcs, npc => !string.IsNullOrWhiteSpace(npc.CompanionId));
		Assert.Equal("elowen-dawnlight", hearthglenCompanion.CompanionId);
		Assert.DoesNotContain(hearthglen.Npcs, npc => npc.CompanionId == "brann-ironfoot" || npc.CompanionId == "pip-quickfingers");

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
		var tower = data.Maps.Single(map => map.Id == "westwatch");
		var shrine = data.Maps.Single(map => map.Id == "shrine-of-the-first-vow");
		var temple = data.Maps.Single(map => map.Id == "millbrook-temple");
		var encounter = data.Encounters.Single(candidate => candidate.Id == "westwatch-vigil");
		var log = new QuestLog();

		Assert.True(log.StartQuest(quest));
		Assert.Equal("visit-westwatch", log.GetCurrentObjective(quest).Id);

		Assert.NotEmpty(log.NotifyMapEntered(tower));
		var afterTower = log.NotifyEncounterConfronted(encounter);
		Assert.Contains(afterTower, update => update.Contains("Objective complete", StringComparison.Ordinal));
		Assert.Equal("visit-shrine-of-the-first-vow", log.GetCurrentObjective(quest).Id);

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

	private static PathfinderCharacter CreateCharacter(GameData data, string name)
	{
		return CharacterBuilder.Create(
			data,
			name,
			"human",
			"human-skilled",
			"acolyte",
			"wizard",
			Ability.Intelligence,
			new Dictionary<Ability, int>
			{
				[Ability.Strength] = 2,
				[Ability.Dexterity] = 2,
				[Ability.Constitution] = 1,
				[Ability.Charisma] = 1
			},
			new[] { Skill.Arcana, Skill.Crafting });
	}
}
