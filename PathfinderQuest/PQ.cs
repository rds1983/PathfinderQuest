using AssetManagementBase;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using NLog;
using PathfinderQuest.Data;
using PathfinderQuest.Model;
using PathfinderQuest.UI;

namespace PathfinderQuest;

public static class PQ
{
	private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

	public static Game1 Game { get; set; }
	public static AssetManager Assets { get; set; }
	public static GameData Data { get; set; }
	public static SaveStore Saves { get; set; }
	public static GameLaunchOptions LaunchOptions { get; set; } = new();
	public static TextureRegionAtlas HeroAtlas { get; set; }
	public static TextureRegionAtlas BattleAtlas { get; set; }
	public static TextureRegionAtlas PortraitAtlas { get; set; }
	public static GameView GameView { get; set; }
	public static string CurrentSaveName { get; set; } = string.Empty;
	public static PathfinderCharacter PlayerCharacter { get; set; }
	public static Party Party { get; set; }
	public static QuestLog QuestLog { get; set; }
	public static StoryState StoryState { get; set; } = new();
	public static Inventory Inventory { get; set; }
	public static EncounterDefinition LaunchFight { get; set; }
	public static string PendingMapId { get; set; } = "hearthglen";
	public static int PendingTileX { get; set; } = 9;
	public static int PendingTileY { get; set; } = 5;
	public static FacingDirection PendingFacing { get; set; } = FacingDirection.Down;
	public static IReadOnlyList<string> PendingOpenedLootPoints { get; set; } = Array.Empty<string>();
	public static bool RestoredFromSave { get; set; }

	public static Desktop Desktop => Game.Desktop;
	public static GraphicsDevice GraphicsDevice => Game.GraphicsDevice;

	public static void ShowScreen(Widget screen)
	{
		Desktop.Root = screen;
		GameView = screen as GameView;
	}

	public static void Exit()
	{
		Game.Exit();
	}

	public static void PlaySave(string saveName)
	{
		if (string.IsNullOrWhiteSpace(saveName))
		{
			ShowScreen(new SaveSelectScreen());
			return;
		}

		try
		{
			var saveData = Saves.LoadData(saveName, Data);
			StartSession(saveName, saveData);
		}
		catch (Exception ex)
		{
			Logger.Error(ex, "Failed to load save '{0}'", saveName);
			ShowScreen(new SaveSelectScreen());
		}
	}

	public static void RestartFromSave(string saveName)
	{
		if (string.IsNullOrWhiteSpace(saveName))
		{
			ShowScreen(new SaveSelectScreen());
			return;
		}

		try
		{
			var normalizedName = SaveStore.NormalizeName(saveName);
			var original = Saves.LoadData(normalizedName, Data);
			var fresh = BuildRestartData(original, Data.Settings.StartingGold);
			Saves.Save(normalizedName, fresh);
			StartSession(normalizedName, fresh);
		}
		catch (Exception ex)
		{
			Logger.Error(ex, "Failed to restart from save '{0}'", saveName);
			ShowScreen(new SaveSelectScreen());
		}
	}

	public static SaveData BuildRestartData(SaveData original, int startingGold)
	{
		ArgumentNullException.ThrowIfNull(original);
		if (original.Character is null)
			throw new ArgumentException("Save data must contain a character.", nameof(original));
		original.Character.ClearEquipment();
		return new SaveData
		{
			Character = original.Character,
			Gold = startingGold
		};
	}

	public static void StartSession(string saveName, SaveData data)
	{
		ArgumentNullException.ThrowIfNull(data);
		var normalizedName = SaveStore.NormalizeName(saveName);
		CurrentSaveName = normalizedName;
		var hero = data.Character;
		PlayerCharacter = hero;

		var party = new Party(Data.Settings.MaxPartySize);
		party.AddHero(hero);

		foreach (var companion in Data.Companions)
			companion.Character?.ClearEquipment();
		hero.ClearEquipment();

		foreach (var companionId in data.Companions)
		{
			var definition = Data.Companions.FirstOrDefault(companion => companion.Id == companionId);
			if (definition?.Character is null)
			{
				Logger.Warn("Ignoring unknown companion '{0}' from save '{1}'", companionId, normalizedName);
				continue;
			}

			party.TryRecruit(definition.Character, definition.Id);
		}

		var equipmentOwners = new List<(string OwnerId, PathfinderCharacter Character)>
		{
			(SaveData.HeroOwnerId, hero)
		};
		for (var i = 0; i < party.CompanionIds.Count; i++)
			equipmentOwners.Add((party.CompanionIds[i], party.Members[i + 1]));

		foreach (var entry in data.Equipment ?? Array.Empty<EquipmentEntry>())
		{
			var owner = equipmentOwners.FirstOrDefault(candidate => candidate.OwnerId == entry.OwnerId);
			if (owner.Character is not null && entry.Item.Slot == entry.Slot)
				owner.Character.Equip(entry.Item);
		}

		Party = party;

		foreach (var entry in data.CompanionProgress ?? Array.Empty<CompanionProgressEntry>())
		{
			var index = party.CompanionIds.ToList().IndexOf(entry.OwnerId);
			if (index < 0)
			{
				Logger.Warn("Ignoring progression for unknown party companion '{0}' in save '{1}'", entry.OwnerId, normalizedName);
				continue;
			}

			party.Members[index + 1].RestoreProgression(
				entry.Level,
				entry.ExperiencePoints,
				entry.PendingFeatChoices,
				entry.PendingAbilityChoices,
				entry.Feats,
				entry.Abilities);
		}

		var questLog = new QuestLog();
		if (data.Quests is { Length: > 0 })
		{
			foreach (var entry in data.Quests)
				questLog.RestoreQuest(entry.Quest, entry.CompletedObjectives, entry.IsCompleted);
		}
		else
		{
			foreach (var quest in Data.Quests)
			{
				if (quest.StartAutomatically && questLog.StartQuest(quest))
					Logger.Info("Started quest '{0}' ({1})", quest.Name, quest.Id);
			}
		}
		QuestLog = questLog;
		StoryState = new StoryState();
		StoryState.RestoreState(data.StoryFlags, data.PlayedScenes, data.TriggeredTriggers);

		var inventory = new Inventory(data.Gold);
		foreach (var entry in data.Items ?? Array.Empty<ItemEntry>())
			inventory.AddItem(entry.Item, entry.Count);
		Inventory = inventory;

		PendingMapId = data.MapId;
		PendingTileX = data.TileX;
		PendingTileY = data.TileY;
		PendingFacing = data.Facing;
		PendingOpenedLootPoints = data.OpenedLootPoints ?? Array.Empty<string>();
		RestoredFromSave = data.Quests is { Length: > 0 };

		Logger.Info(
			"Started game in save '{0}' with hero '{1}' ({2} {3}, level {4}); party {5}/{6}",
			normalizedName,
			hero.Name,
			hero.Ancestry.Name,
			hero.Class.Name,
			hero.Level,
			party.Members.Count,
			party.MaxSize);
		var view = new GameView();
		ShowScreen(view);
		view.OpenLaunchOverlays();
		if (!RestoredFromSave)
		{
			var intro = SceneTriggerMatcher.FindNextScene(Data.Scripts, StoryState, QuestLog, SceneTriggerKind.NewGame);
			if (intro is not null)
				ShowScreen(new SceneScreen(intro, view));
		}
	}

	public static void SaveGameState()
	{
		if (PlayerCharacter is null || Party is null || GameView is null || string.IsNullOrWhiteSpace(CurrentSaveName))
			return;

		Saves.Save(CurrentSaveName, GameView.BuildSaveData());
	}

	public static bool SaveGameStateAs(string saveName)
	{
		if (PlayerCharacter is null || Party is null || GameView is null)
			return false;

		try
		{
			var normalizedName = SaveStore.NormalizeName(saveName);
			Saves.Save(normalizedName, GameView.BuildSaveData());
			CurrentSaveName = normalizedName;
			return true;
		}
		catch (Exception ex)
		{
			Logger.Error(ex, "Failed to save game as '{0}'", saveName);
			return false;
		}
	}

	public static void ShowSaveNameDialog(string title, string initialName, Action<string> onSave, Action onCancel = null)
	{
		SaveNameScreen dialog = null;
		void Close()
		{
			if (dialog is not null)
				Desktop.Widgets.Remove(dialog);
		}

		dialog = new SaveNameScreen(
			title,
			initialName,
			saveName =>
			{
				Close();
				onSave?.Invoke(saveName);
			},
			() =>
			{
				Close();
				onCancel?.Invoke();
			})
		{
			IsModal = true,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			VerticalAlignment = VerticalAlignment.Stretch
		};
		Desktop.Widgets.Add(dialog);
	}

	public static void SavePartyState()
	{
		SaveGameState();
	}

	public static void LogInfo(string message, params object[] args)
	{
		Logger.Info(message, args);
	}

	public static void LogWarn(string message, params object[] args)
	{
		Logger.Warn(message, args);
	}

	public static void LogError(Exception exception, string message, params object[] args)
	{
		Logger.Error(exception, message, args);
	}
}
