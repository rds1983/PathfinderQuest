using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Data;

public sealed class GameDataLoaderTests
{
	[Fact]
	public void Load_ShippedData_LoadsSettingsMapsAndCharacterRules()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));

		var data = GameDataLoader.Load(loader);

		Assert.Equal("Pathfinder Quest", data.Settings.Title);
		Assert.Equal(4, data.Settings.MaxPartySize);
		Assert.Equal(150, data.Settings.StartingGold);
		Assert.Equal(14, data.Items.Count);
		Assert.Equal(8, data.Abilities.Count);
		Assert.Equal(3, data.AiProfiles.Count);
		Assert.Equal(10, data.Progression.Levels.Length);
		Assert.Equal(100, data.Progression.Levels[1].Experience);
		Assert.Equal(14, data.Maps.Count);
		var town = data.Maps.Single(m => m.Id == "hearthglen");
		Assert.Contains(data.Maps, map => map.Id == "overworld");
		Assert.Contains(data.Maps, map => map.Id == "hearthglen-inn");
		Assert.Contains(data.Maps, map => map.Id == "hearthglen-shop");
		Assert.Contains(data.Maps, map => map.Id == "hearthglen-house");
		Assert.Contains(data.Maps, map => map.Id == "hearthglen-hall");
		Assert.Contains(data.Maps, map => map.Id == "millbrook");
		Assert.Contains(data.Maps, map => map.Id == "millbrook-inn");
		Assert.Contains(data.Maps, map => map.Id == "millbrook-temple");
		Assert.Contains(data.Maps, map => map.Id == "millbrook-house");
		Assert.Contains(data.Maps, map => map.Id == "millbrook-storehouse");
		Assert.Contains(data.Maps, map => map.Id == "gloomroot-cave");
		Assert.Contains(data.Maps, map => map.Id == "westwatch");
		Assert.Contains(data.Maps, map => map.Id == "shrine-of-the-first-vow");
		var millbrook = data.Maps.Single(m => m.Id == "millbrook");
		Assert.Equal(MapKind.Town, millbrook.Kind);
		Assert.Equal(4, millbrook.Doors.Length);
		Assert.Equal(5, millbrook.Npcs.Length);
		Assert.Single(millbrook.PointsOfInterest);
		Assert.Single(town.PointsOfInterest);
		Assert.Equal(5, town.Npcs.Length);
		Assert.Equal(NpcService.Temple, data.Maps.Single(m => m.Id == "millbrook-temple").Npcs[0].Service);
		Assert.Equal(4, town.Doors.Length);
		Assert.Single(data.Shops);
		var overworld = data.Maps.Single(m => m.Id == "overworld");
		Assert.Equal(MapKind.Overworld, overworld.Kind);
		Assert.Equal(MapKind.Town, town.Kind);
		Assert.Equal(MapKind.Interior, data.Maps.Single(m => m.Id == "hearthglen-inn").Kind);
		Assert.Equal(3, overworld.PointsOfInterest.Length);
		Assert.Equal(5, overworld.Locations.Length);
		Assert.Empty(overworld.Exits);
		Assert.Equal(5, overworld.Enemies.Length);
		Assert.Equal(7, data.Encounters.Count);
		var brood = data.Encounters.Single(e => e.Id == "gloomroot-brood");
		Assert.Equal(DangerLevel.Hard, brood.Danger);
		Assert.Equal(Skill.Nature, brood.LoreSkill);
		Assert.Equal("Giant Spider", Assert.Single(brood.Enemies).Name);
		Assert.Equal(4, data.Quests.Count);
		var trouble = data.Quests.Single(quest => quest.Id == "trouble-in-the-wilds");
		Assert.False(trouble.StartAutomatically);
		Assert.Equal(5, trouble.Objectives.Length);
		Assert.Same(data.Maps.Single(map => map.Id == "millbrook"), trouble.Objectives[0].TargetMap);
		Assert.Same(data.Maps.Single(map => map.Id == "millbrook-temple"), trouble.Objectives[1].TargetMap);
		Assert.Same(data.Encounters.Single(encounter => encounter.Id == "gloomroot-brood"), trouble.Objectives[2].TargetEncounter);
		Assert.Same(data.Maps.Single(map => map.Id == "gloomroot-cave"), trouble.Objectives[3].TargetMap);
		Assert.Equal("gloomroot-rune", trouble.Objectives[3].TargetPointOfInterest.Id);
		Assert.Same(town, trouble.Objectives[4].TargetMap);
		Assert.Equal("elder", trouble.Objectives[4].TargetNpc.Id);
		Assert.Same(town, trouble.GiverMap);
		Assert.Same(trouble.Objectives[4].TargetNpc, trouble.GiverNpc);
		Assert.False(string.IsNullOrWhiteSpace(trouble.GiverCompletedLine));
		Assert.False(string.IsNullOrWhiteSpace(trouble.GiverIdleLine));
		Assert.All(trouble.Objectives, objective => Assert.False(string.IsNullOrWhiteSpace(objective.GiverLine)));
		var talk = data.Quests.Single(quest => quest.Id == "talk-to-elder-marlow");
		Assert.True(talk.StartAutomatically);
		Assert.Same(trouble, Assert.Single(talk.Unlocks));
		var talkObjective = Assert.Single(talk.Objectives);
		Assert.Equal(QuestObjectiveType.TalkToNpc, talkObjective.Type);
		Assert.Same(town, talkObjective.TargetMap);
		Assert.Equal("elder", talkObjective.TargetNpc.Id);
		var templeQuest = data.Quests.Single(quest => quest.Id == "temple-blessing");
		Assert.False(templeQuest.StartAutomatically);
		Assert.Same(data.Maps.Single(map => map.Id == "millbrook-temple"), templeQuest.Objectives[0].TargetMap);
		Assert.Equal(8, data.Dialogues.Count);
		var elderDialogue = data.Dialogues.Single(d => d.Id == "elder-marlow");
		Assert.Equal(5, elderDialogue.Lines.Length);
		Assert.Equal("Elder Marlow", elderDialogue.Lines[0].Speaker);
		Assert.Equal("portrait-elder", elderDialogue.Lines[0].PortraitId);
		var elderNpc = town.GetNpcAt(10, 6);
		Assert.NotNull(elderNpc);
		Assert.Equal("elder-marlow", elderNpc.DialogueScript.Id);
		Assert.Equal("wren-child", data.Maps.Single(m => m.Id == "millbrook").GetNpcAt(13, 9).DialogueScript.Id);
		var wolves = data.Encounters.Single(e => e.Id == "wilds-wolves");
		Assert.Equal("Hungry Wolves", wolves.Name);
		Assert.Equal(70, wolves.Experience);
		Assert.Equal(15, wolves.Gold);
		Assert.Same(data.Items.Single(item => item.Id == "rations"), Assert.Single(wolves.RewardItems));
		Assert.Equal(DangerLevel.Moderate, wolves.Danger);
		Assert.Equal(Skill.Nature, wolves.LoreSkill);
		Assert.Equal(2, wolves.Enemies.Length);

		MapResolver.ResolveLinks(data.Maps, data.Encounters, data.Shops, data.Dialogues, data.Items);
		Assert.Same(elderDialogue, elderNpc.DialogueScript);
		Assert.Same(data.Dialogues.Single(d => d.Id == "wren-child"), data.Maps.Single(m => m.Id == "millbrook").GetNpcAt(13, 9).DialogueScript);
		var breeShop = data.Shops.Single(s => s.Id == "bree-goods");
		Assert.Same(data.Items.Single(item => item.Id == "hemp-rope"), breeShop.Wares.Single(ware => ware.Id == "hemp-rope"));
		Assert.Single(data.Maps.SelectMany(map => map.Npcs), npc => npc.Service == NpcService.Shop);
		var cave = data.Maps.Single(m => m.Id == "gloomroot-cave");
		var westChest = cave.PointsOfInterest.Single(poi => poi.Id == "gloomroot-west-chest");
		Assert.Equal(35, westChest.Gold);
		Assert.Same(data.Items.Single(item => item.Id == "iron-key"), Assert.Single(westChest.LootItems));
		var eastChest = cave.PointsOfInterest.Single(poi => poi.Id == "gloomroot-east-chest");
		Assert.Equal(25, eastChest.Gold);
		Assert.Equal(4, eastChest.LootItems.Length);
		Assert.All(eastChest.LootItems, item => Assert.Contains(item, data.Items));
		var shopMap = data.Maps.Single(m => m.Id == "hearthglen-shop");
		var breeNpc = shopMap.GetNpcAt(4, 2);
		Assert.NotNull(breeNpc);
		Assert.Equal("Bree Thistlewick", breeNpc.Name);
		Assert.Equal(NpcService.Shop, breeNpc.Service);
		Assert.Same(breeShop, breeNpc.Shop);
		Assert.Null(town.GetNpcAt(12, 9));
		var millbrookInn = data.Maps.Single(m => m.Id == "millbrook-inn");
		Assert.Equal(NpcService.Inn, millbrookInn.Npcs[0].Service);
		var shrineTrigger = overworld.GetTriggerAt(3, 5);
		Assert.NotNull(shrineTrigger);
		Assert.Same(data.Encounters.Single(e => e.Id == "shrine-sentinel"), shrineTrigger.Encounter);
		var caveTroll = overworld.GetEnemyAt(13, 3);
		Assert.NotNull(caveTroll);
		Assert.Equal("enemy-troll", caveTroll.RegionId);
		Assert.Same(data.Encounters.Single(e => e.Id == "cave-troll"), caveTroll.Encounter);
		Assert.Equal(DangerLevel.Impossible, caveTroll.Encounter.Danger);
		var hearthglenLocation = overworld.GetLocationAt(5, 11);
		Assert.NotNull(hearthglenLocation);
		Assert.Same(town, hearthglenLocation.TargetMap);
		Assert.Equal("location-town", hearthglenLocation.RegionId);
		var caveLocation = overworld.GetLocationAt(12, 3);
		Assert.NotNull(caveLocation);
		Assert.Same(data.Maps.Single(m => m.Id == "gloomroot-cave"), caveLocation.TargetMap);

		Assert.Equal(4, data.Ancestries.Count);
		Assert.Equal(8, data.Heritages.Count);
		Assert.Equal(4, data.Backgrounds.Count);
		Assert.Equal(8, data.Feats.Count);
		Assert.Equal(5, data.Classes.Count);
		Assert.Equal(17, data.Skills.Count);
		var acrobatics = data.Skills.Single(s => s.Skill == Skill.Acrobatics);
		Assert.False(string.IsNullOrWhiteSpace(acrobatics.Description));
		Assert.Equal(3, data.Companions.Count);
		foreach (var companion in data.Companions)
			Assert.Equal(companion.Name, companion.Character.Name);
		Assert.Contains(town.Npcs, npc => npc.CompanionId == "elowen-dawnlight");
		Assert.DoesNotContain(town.Npcs, npc => npc.CompanionId == "brann-ironfoot" || npc.CompanionId == "pip-quickfingers");
		Assert.Contains(millbrook.Npcs, npc => npc.CompanionId == "brann-ironfoot");
		Assert.Contains(data.Maps.Single(m => m.Id == "shrine-of-the-first-vow").Npcs, npc => npc.CompanionId == "pip-quickfingers");

		var dwarf = data.Ancestries.Single(a => a.Id == "dwarf");
		Assert.Equal(10, dwarf.HitPoints);
		Assert.Equal(CharacterSize.Medium, dwarf.Size);
		Assert.Equal(20, dwarf.Speed);
		Assert.Contains(Ability.Constitution, dwarf.AbilityBoosts);
		Assert.Contains(Ability.Wisdom, dwarf.AbilityBoosts);
		Assert.Contains(Ability.Charisma, dwarf.AbilityFlaws);
		Assert.Contains("dwarf", dwarf.Traits);

		var human = data.Ancestries.Single(a => a.Id == "human");
		Assert.Equal(2, human.FreeAbilityBoosts);
		Assert.Empty(human.AbilityBoosts);

		Assert.All(data.Heritages, heritage => Assert.Contains(data.Ancestries, ancestry => ancestry.Id == heritage.AncestryId));
		Assert.All(data.Backgrounds, background => Assert.Contains(data.Feats, feat => feat.Id == background.SkillFeatId));

		var acolyte = data.Backgrounds.Single(b => b.Id == "acolyte");
		Assert.Equal(Skill.Religion, acolyte.TrainedSkill);
		Assert.Equal("student-of-the-canon", acolyte.SkillFeatId);

		var studentFeat = data.Feats.Single(f => f.Id == "student-of-the-canon");
		Assert.Equal(FeatCategory.Skill, studentFeat.Category);

		var wizard = data.Classes.Single(c => c.Id == "wizard");
		Assert.Equal(6, wizard.HitPointsPerLevel);
		Assert.Contains(Ability.Intelligence, wizard.KeyAbilities);
		Assert.Equal(ProficiencyRank.Expert, wizard.Saves.Will);
		Assert.Equal(ProficiencyRank.Untrained, wizard.DefenseRank);
		Assert.Equal(ProficiencyRank.Trained, wizard.PerceptionRank);
		Assert.Equal(2, wizard.TrainedSkillCount);
		Assert.Contains(Skill.Arcana, wizard.ClassSkills);
		Assert.Same(data.Abilities.Single(a => a.Id == "fire-bolt"), Assert.Single(wizard.Abilities));
		var healingPotion = data.Items.Single(item => item.Id == "healing-potion");
		Assert.Equal(ItemKind.Consumable, healingPotion.Kind);
		Assert.Same(data.Abilities.Single(a => a.Id == "healing-potion"), healingPotion.Ability);
		var casterProfile = data.AiProfiles.Single(profile => profile.Id == "caster");
		Assert.Equal(EnemyAiTargeting.LowestArmorClass, casterProfile.Targeting);
		Assert.Equal(4, casterProfile.PreferredRangeTiles);
		Assert.Equal(3, casterProfile.AbilityWeights.Length);

		var monk = data.Classes.Single(c => c.Id == "monk");
		Assert.Equal("Monk", monk.Name);
		Assert.Equal(10, monk.HitPointsPerLevel);
		Assert.Contains(Ability.Strength, monk.KeyAbilities);
		Assert.Contains(Ability.Dexterity, monk.KeyAbilities);
		Assert.Equal(ProficiencyRank.Expert, monk.Saves.Fortitude);
		Assert.Equal(ProficiencyRank.Expert, monk.Saves.Reflex);
		Assert.Equal(ProficiencyRank.Expert, monk.Saves.Will);
		Assert.Equal(3, monk.TrainedSkillCount);
		Assert.Contains(Skill.Acrobatics, monk.ClassSkills);
		Assert.Contains(Skill.Athletics, monk.ClassSkills);
	}

	[Fact]
	public void Load_NoConfigCategory_Throws()
	{
		var root = Path.Combine(Path.GetTempPath(), "PathfinderQuestTests", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		try
		{
			var loader = new JsonDataLoader(root);

			Assert.Throws<DirectoryNotFoundException>(() => GameDataLoader.Load(loader));
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}
}
