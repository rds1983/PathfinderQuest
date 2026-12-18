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
	public static GameSession Session { get; set; }
	public static GameView GameView { get; set; }
	public static int SelectedSlot { get; set; }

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
				var slotData = SaveSlots.LoadData(slotIndex);
				var request = slotData.Character;
				var character = CharacterBuilder.Create(Data, request);
				StartSession(slotIndex, request, character, slotData.Companions);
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

	public static void StartSession(int slotIndex, CharacterBuildRequest buildRequest, PathfinderCharacter hero, IReadOnlyList<string> companionIds)
	{
		var party = new Party(Data.Settings.MaxPartySize);
		party.AddHero(hero);

		foreach (var companionId in companionIds)
		{
			var definition = Data.Companions.FirstOrDefault(companion => companion.Id == companionId);
			if (definition is null)
			{
				Logger.Warn("Ignoring unknown companion '{0}' from save slot {1}", companionId, slotIndex);
				continue;
			}

			try
			{
				var companion = CompanionBuilder.Create(Data, definition);
				party.TryRecruit(companion, definition.Id);
			}
			catch (Exception ex)
			{
				Logger.Error(ex, "Failed to restore companion '{0}' from save slot {1}", companionId, slotIndex);
			}
		}

		Session = new GameSession(slotIndex, buildRequest, hero, party);
		Logger.Info(
			"Started game in slot {0} with hero '{1}' ({2} {3}, level {4}); party {5}/{6}",
			slotIndex,
			hero.Name,
			hero.Ancestry.Name,
			hero.Class.Name,
			hero.Level,
			party.Members.Count,
			party.MaxSize);
		ShowScreen(new GameView());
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
