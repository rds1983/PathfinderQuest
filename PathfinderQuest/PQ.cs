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
	public static SaveSlotStore SaveSlots { get; set; }
	public static GameLaunchOptions LaunchOptions { get; set; } = new();
	public static TextureRegionAtlas HeroAtlas { get; set; }
	public static TextureRegionAtlas PortraitAtlas { get; set; }
	public static GameView GameView { get; set; }
	public static int SelectedSlot { get; set; }
	public static PathfinderCharacter PlayerCharacter { get; set; }
	public static Party Party { get; set; }
	public static QuestLog QuestLog { get; set; }
	public static Inventory Inventory { get; set; }
	public static string PendingMapId { get; set; } = "first-town";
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

	public static void PlaySlot(int slotIndex)
	{
		if (SaveSlots.IsUsed(slotIndex))
		{
			try
			{
				var slotData = SaveSlots.LoadData(slotIndex, Data);
				StartSession(slotIndex, slotData);
			}
			catch (Exception ex)
			{
				Logger.Error(ex, "Failed to load save slot {0}", slotIndex);
				ShowScreen(new SlotSelectScreen());
			}
			return;
		}

		SelectedSlot = slotIndex;
		ShowScreen(new CharacterCreationScreen());
	}

	public static void StartSession(int slotIndex, SaveSlotData data)
	{
		ArgumentNullException.ThrowIfNull(data);
		SelectedSlot = slotIndex;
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
				Logger.Warn("Ignoring unknown companion '{0}' from save slot {1}", companionId, slotIndex);
				continue;
			}

			party.TryRecruit(definition.Character, definition.Id);
		}

		var equipmentOwners = new List<(string OwnerId, PathfinderCharacter Character)>
		{
			(SaveSlotData.HeroOwnerId, hero)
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
			"Started game in slot {0} with hero '{1}' ({2} {3}, level {4}); party {5}/{6}",
			slotIndex,
			hero.Name,
			hero.Ancestry.Name,
			hero.Class.Name,
			hero.Level,
			party.Members.Count,
			party.MaxSize);
		var view = new GameView();
		ShowScreen(view);
		view.OpenLaunchOverlays();
	}

	public static void SaveGameState()
	{
		if (PlayerCharacter is null || Party is null || GameView is null)
			return;

		SaveSlots.Save(SelectedSlot, GameView.BuildSaveSlotData());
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
