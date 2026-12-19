using System.Xml.Linq;
using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class MonsterDataTests
{
	private static readonly string[] StarterMonsterIds =
	{
		"wolf", "dire-wolf", "goblin-warrior", "goblin-dog", "hobgoblin", "hobgoblin-archer",
		"bandit", "giant-spider", "hunting-spider", "giant-bat", "stirge", "giant-centipede",
		"cave-scorpion", "giant-rat", "gray-ooze", "troll", "animated-statue", "skeleton",
		"skeleton-warrior", "zombie", "ghoul", "shadow", "wraith", "young-red-dragon",
		"young-blue-dragon",
		"animated-armor", "animated-object", "gargoyle", "specter", "ghost", "wight",
		"poltergeist", "skeleton-champion", "dread-wraith", "stone-golem", "giant-owl",
		"raven-swarm",
		"duergar", "duergar-taskmaster", "kobold", "kobold-warrior", "derro", "orc",
		"orc-brute", "ogre", "ogre-mage", "worg", "ankheg", "giant-ant",
		"earth-elemental", "clay-golem", "basilisk", "cockatrice", "rust-monster", "xorn",
		"giant-wasp", "giant-mantis", "giant-leech", "bat-swarm", "dryad", "nymph",
		"grig", "pixie", "sprite", "satyr", "treant", "assassin-vine",
		"shambling-mound", "will-o-wisp", "giant-bear", "giant-boar", "blighted-bear",
		"blighted-boar", "banshee",
		"brigand", "highwayman", "cultist", "zealot", "dawnwarden-knight", "ghast",
		"vampire-spawn", "revenant", "mummy", "graveknight", "pale-herald", "morvane",
		"allip", "mohrg", "hill-giant", "frost-giant", "winter-wolf", "forest-drake",
		"shadow-drake", "wyvern", "dragon-turtle", "adult-red-dragon", "adult-blue-dragon",
		"winter-witch", "ice-troll", "fire-elemental", "water-elemental", "air-elemental",
		"imp", "quasit", "dretch", "couatl", "barghest", "gelatinous-cube",
		"ochre-jelly", "black-pudding", "rat-swarm", "spider-swarm", "insect-swarm",
		"elite-goblin-warrior", "elite-orc-brute", "young-dire-wolf", "young-forest-drake",
		"ancient-treant", "ancient-mummy", "blighted-wolf", "blighted-giant-spider",
		"skeletal-bandit", "skeletal-dawnwarden-knight", "stirge-swarm", "giant-centipede-swarm"
	};

	[Fact]
	public void Load_AllStarterMonstersResolveWithUniqueIdsNamesAndValidSprites()
	{
		var data = LoadData();

		Assert.Equal(StarterMonsterIds.Length, data.Monsters.Count);
		Assert.All(StarterMonsterIds, id => Assert.Contains(data.Monsters, monster => monster.Id == id));
		Assert.Equal(data.Monsters.Count, data.Monsters.Select(monster => monster.Id).Distinct(StringComparer.Ordinal).Count());
		Assert.Equal(data.Monsters.Count, data.Monsters.Select(monster => monster.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
		Assert.Equal(data.Monsters.Count, data.Monsters.Select(monster => monster.SpriteId).Distinct(StringComparer.Ordinal).Count());

		var spriteIds = LoadSpriteRegionIds();
		foreach (var monster in data.Monsters)
		{
			monster.EnsureValid();
			Assert.NotNull(monster.AiProfile);
			Assert.Equal(monster.AiProfileId, monster.AiProfile.Id);
			Assert.Equal(monster.AbilityIds.Length, monster.Abilities.Length);
			Assert.All(monster.Abilities, ability => Assert.Contains(data.Abilities, candidate => ReferenceEquals(candidate, ability)));
			Assert.Equal(monster.LootItemIds.Length, monster.LootItems.Length);
			Assert.All(monster.LootItems, item => Assert.Contains(data.Items, candidate => ReferenceEquals(candidate, item)));
			Assert.Contains(monster.SpriteId, spriteIds);
			Assert.NotEmpty(monster.Attacks);
			Assert.True(monster.MaxHitPoints > 0);
			Assert.True(monster.ArmorClass > 0);
			Assert.True(monster.Experience > 0);
		}

		foreach (var encounter in data.Encounters)
		{
			foreach (var enemyGroup in encounter.Enemies)
			{
				Assert.NotNull(enemyGroup.Monster);
				Assert.Equal(enemyGroup.MonsterId, enemyGroup.Monster.Id);
				Assert.Equal(enemyGroup.Name, enemyGroup.Monster.Name);
			}
		}
	}

	[Fact]
	public void Load_RejectsMonsterWithUnknownAbility()
	{
		var error = AssertLoadFails(root =>
		{
			var path = Path.Combine(root, "Monsters", "wolf.json");
			File.WriteAllText(path, File.ReadAllText(path).Replace("\"abilityIds\": []", "\"abilityIds\": [\"not-a-real-ability\"]"));
		});

		Assert.Contains("unknown ability", error.Message);
	}

	[Fact]
	public void Load_RejectsMonsterWithUnknownAiProfileAndLootItem()
	{
		var profileError = AssertLoadFails(root =>
		{
			var path = Path.Combine(root, "Monsters", "wolf.json");
			File.WriteAllText(path, File.ReadAllText(path).Replace("\"aiProfileId\": \"skirmisher\"", "\"aiProfileId\": \"missing-profile\""));
		});
		Assert.Contains("unknown AI profile", profileError.Message);

		var lootError = AssertLoadFails(root =>
		{
			var path = Path.Combine(root, "Monsters", "bandit.json");
			File.WriteAllText(path, File.ReadAllText(path).Replace("\"lootItemIds\": [", "\"lootItemIds\": [\"missing-item\", "));
		});
		Assert.Contains("unknown loot item", lootError.Message);
	}

	[Fact]
	public void Load_RejectsDuplicateMonsterIdAndName()
	{
		var idError = AssertLoadFails(root =>
		{
			var path = Path.Combine(root, "Monsters", "wolf.json");
			File.WriteAllText(path, File.ReadAllText(path).Replace("\"id\": \"wolf\"", "\"id\": \"dire-wolf\""));
		});
		Assert.Contains("Duplicate monster id", idError.Message);

		var nameError = AssertLoadFails(root =>
		{
			var path = Path.Combine(root, "Monsters", "wolf.json");
			File.WriteAllText(path, File.ReadAllText(path).Replace("\"name\": \"Wolf\"", "\"name\": \"Dire Wolf\""));
		});
		Assert.Contains("Duplicate monster name", nameError.Message);
	}

	[Fact]
	public void Load_MonsterTemplatesAndVariantsBuildFullMonsters()
	{
		var data = LoadData();

		Assert.Equal(6, data.MonsterTemplates.Count);
		Assert.Equal(12, data.MonsterVariants.Count);
		Assert.All(data.MonsterVariants, variant => Assert.Contains(data.Monsters, monster => monster.Id == variant.Id));

		var goblin = data.Monsters.Single(monster => monster.Id == "goblin-warrior");
		var elite = data.Monsters.Single(monster => monster.Id == "elite-goblin-warrior");
		Assert.Equal("Elite Goblin Warrior", elite.Name);
		Assert.Equal(goblin.Level + 1, elite.Level);
		Assert.Equal(23, elite.MaxHitPoints);
		Assert.Equal(goblin.ArmorClass + 2, elite.ArmorClass);
		Assert.Equal(goblin.Experience * 2, elite.Experience);
		Assert.Contains(elite.Abilities, ability => ability.Id == "power-strike");
		Assert.Contains("elite", elite.Traits);

		var direWolf = data.Monsters.Single(monster => monster.Id == "dire-wolf");
		var young = data.Monsters.Single(monster => monster.Id == "young-dire-wolf");
		Assert.Equal("Young Dire Wolf", young.Name);
		Assert.True(young.MaxHitPoints < direWolf.MaxHitPoints);
		Assert.True(young.Level < direWolf.Level);
		Assert.Contains("young", young.Traits);

		var ancient = data.Monsters.Single(monster => monster.Id == "ancient-treant");
		Assert.Equal(MonsterRole.Boss, ancient.Role);
		Assert.True(ancient.Level > data.Monsters.Single(monster => monster.Id == "treant").Level);

		var blighted = data.Monsters.Single(monster => monster.Id == "blighted-wolf");
		Assert.Contains(blighted.Resistances, entry => entry.DamageType == "poison" && entry.Value == 3);
		Assert.Contains(blighted.Weaknesses, entry => entry.DamageType == "radiant" && entry.Value == 5);

		var skeletal = data.Monsters.Single(monster => monster.Id == "skeletal-bandit");
		Assert.Equal(MonsterType.Undead, skeletal.Type);
		Assert.Contains("undead", skeletal.Traits);
		Assert.Contains(skeletal.Resistances, entry => entry.DamageType == "piercing" && entry.Value == 5);
		Assert.Contains(skeletal.Weaknesses, entry => entry.DamageType == "bludgeoning" && entry.Value == 5);

		var swarm = data.Monsters.Single(monster => monster.Id == "stirge-swarm");
		Assert.Equal("Stirge Swarm", swarm.Name);
		Assert.Contains("swarm", swarm.Traits);
		Assert.Equal("monster-stirge-swarm", swarm.SpriteId);
	}

	[Fact]
	public void Bestiary_HasLevelEnvironmentAndRoleSpread()
	{
		var data = LoadData();

		Assert.All(Enumerable.Range(1, 9), level => Assert.Contains(data.Monsters, monster => monster.Level == level));
		Assert.All(data.Monsters, monster => Assert.True(Enum.IsDefined(typeof(MonsterRole), monster.Role)));
		foreach (var role in Enum.GetValues<MonsterRole>())
			Assert.Contains(data.Monsters, monster => monster.Role == role);

		Assert.True(data.Monsters.Select(monster => monster.Environment).Distinct(StringComparer.OrdinalIgnoreCase).Count() >= 20);
		foreach (var region in new[] { "Eastmarch", "Gloomroot", "Ironpeaks", "Sylvanwood", "Silvanor", "Alden", "Hollow Deep", "Blighted North" })
			Assert.Contains(data.Monsters, monster => monster.Environment.Contains(region, StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void EncounterExperience_IsDerivedFromMonsterRewards()
	{
		var data = LoadData();
		var expectedByEncounter = new Dictionary<string, int>
		{
			["wilds-wolves"] = 70,
			["goblin-raiders"] = 75,
			["gloomroot-brood"] = 140,
			["shrine-sentinel"] = 90,
			["cave-troll"] = 150,
			["road-bandits"] = 40,
			["westwatch-vigil"] = 115
		};

		foreach (var encounter in data.Encounters)
		{
			var expected = encounter.Enemies.Sum(enemyGroup => enemyGroup.Count * enemyGroup.Monster.Experience);
			Assert.Equal(expected, encounter.Experience);
			Assert.Equal(expectedByEncounter[encounter.Id], encounter.Experience);
		}
	}

	[Fact]
	public void Combat_UsesMonsterResistancesAndWeaknesses()
	{
		var loader = new JsonDataLoader(JsonRoot);
		var data = GameDataLoader.Load(loader);
		var party = data.Companions.Take(1).Select(companion => companion.Character).ToArray();
		var fight = FightSetLoader.Load(loader, "undead.json");
		var engine = EncounterCombatFactory.Create(fight, party, data, new Random(1));

		var skeleton = engine.Combatants.First(combatant => combatant.Name == "Skeleton Warrior");
		var zombie = engine.Combatants.Single(combatant => combatant.Name == "Zombie");
		Assert.Equal("monster-skeleton-warrior", skeleton.SpriteId);
		Assert.NotEmpty(skeleton.Resistances);
		Assert.NotEmpty(skeleton.Weaknesses);

		Assert.Equal(0, engine.CalculateDamage(skeleton, 5, "piercing"));
		Assert.Equal(10, engine.CalculateDamage(skeleton, 5, "bludgeoning"));
		Assert.Equal(0, engine.CalculateDamage(zombie, 5, "piercing"));
		Assert.Equal(10, engine.CalculateDamage(zombie, 5, "slashing"));
		Assert.Equal(5, engine.CalculateDamage(zombie, 5, "fire"));
	}

	private static string JsonRoot => Path.Combine(AppContext.BaseDirectory, "Assets", "Json");

	private static GameData LoadData()
	{
		var loader = new JsonDataLoader(JsonRoot);
		return GameDataLoader.Load(loader);
	}

	private static HashSet<string> LoadSpriteRegionIds()
	{
		var atlasPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Binary", "Atlases", "Tiles", "placeholder-tiles.xmat");
		Assert.True(File.Exists(atlasPath), $"Expected atlas at '{atlasPath}'.");
		var document = XDocument.Load(atlasPath);
		return document.Descendants("TextureRegion")
			.Select(element => element.Attribute("Id")?.Value)
			.Where(id => !string.IsNullOrWhiteSpace(id))
			.Cast<string>()
			.ToHashSet(StringComparer.Ordinal);
	}

	private static InvalidDataException AssertLoadFails(Action<string> mutate)
	{
		var temporaryRoot = Path.Combine(Path.GetTempPath(), "PathfinderQuestMonsterTests", Guid.NewGuid().ToString("N"));
		CopyDirectory(JsonRoot, temporaryRoot);
		try
		{
			mutate(temporaryRoot);
			var loader = new JsonDataLoader(temporaryRoot);
			return Assert.Throws<InvalidDataException>(() => GameDataLoader.Load(loader));
		}
		finally
		{
			if (Directory.Exists(temporaryRoot))
				Directory.Delete(temporaryRoot, recursive: true);
		}
	}

	private static void CopyDirectory(string source, string destination)
	{
		Directory.CreateDirectory(destination);
		foreach (var file in Directory.EnumerateFiles(source))
			File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
		foreach (var directory in Directory.EnumerateDirectories(source))
			CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
	}
}
