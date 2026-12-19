using AssetManagementBase;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra;
using Myra.Graphics2D.UI;
using Myra.Graphics2D.UI.Styles;
using NLog;
using PathfinderQuest.Data;
using PathfinderQuest.Model;
using PathfinderQuest.UI;

namespace PathfinderQuest;

public class Game1 : Game
{
	private const int WindowWidth = 1900;
	private const int WindowHeight = 1200;
	private const int TargetUpdatesPerSecond = 60;
	private const string HeroAtlasPath = "Atlases/Characters/hero.xmat";
	private const string PortraitAtlasPath = "Atlases/Portraits/portraits.xmat";

	private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

	private readonly GraphicsDeviceManager _graphics;

	public Desktop Desktop { get; private set; }

	public Game1()
	{
		PQ.Game = this;

		_graphics = new GraphicsDeviceManager(this);
		_graphics.PreferredBackBufferWidth = WindowWidth;
		_graphics.PreferredBackBufferHeight = WindowHeight;
		_graphics.SynchronizeWithVerticalRetrace = true;

		IsMouseVisible = true;
		IsFixedTimeStep = true;
		TargetElapsedTime = TimeSpan.FromSeconds(1d / TargetUpdatesPerSecond);
		MaxElapsedTime = TimeSpan.FromMilliseconds(250);
	}

	protected override void LoadContent()
	{
		base.LoadContent();

		MyraEnvironment.Game = this;
		MyraEnvironment.EnableModalDarkening = true;
		MyraEnvironment.DarkeningColor = new Color(0, 0, 0, 160);

		// Phase 1: load all JSON game data.
		var jsonLoader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		PQ.Data = GameDataLoader.Load(jsonLoader);
		var settings = PQ.Data.Settings;
		Window.Title = settings.Title;
		Logger.Info("Loaded game settings: title='{0}', maxPartySize={1}", settings.Title, settings.MaxPartySize);

		var assetsRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "Binary");
		AMBConfiguration.Logger = message => Logger.Debug(message);
		PQ.Assets = AssetManager.CreateFileAssetManager(assetsRoot);
		Logger.Info("XNAssets asset manager root: {0}", assetsRoot);

		MyraAssets.DefaultAssetManager = PQ.Assets;
		Stylesheet.Current = PQ.Assets.LoadStylesheet("UI/styles.xmms");

		// Phase 2: resolve references to runtime assets.
		MapResolver.Resolve(PQ.Data.Maps, PQ.Data.Encounters, PQ.Data.Shops, PQ.Data.Dialogues, PQ.Data.Items, PQ.Assets);
		foreach (var map in PQ.Data.Maps)
			Logger.Info("Loaded map '{0}' ({1}x{2}, tile size {3})", map.Name, map.Width, map.Height, map.TileSize);

		PQ.HeroAtlas = PQ.Assets.LoadTextureRegionAtlas(HeroAtlasPath);
		PQ.BattleAtlas = PQ.Assets.LoadTextureRegionAtlas("Atlases/Tiles/placeholder-tiles.xmat");
		PQ.PortraitAtlas = PQ.Assets.LoadTextureRegionAtlas(PortraitAtlasPath);
		PQ.Saves = new SaveStore(Path.Combine(AppContext.BaseDirectory, "Saves"));
		if (!string.IsNullOrWhiteSpace(PQ.LaunchOptions.FightWith))
		{
			if (string.IsNullOrWhiteSpace(PQ.LaunchOptions.SaveName))
				Logger.Warn("--fightWith '{0}' requires --save to return to a game after combat.", PQ.LaunchOptions.FightWith);
			try
			{
				PQ.LaunchFight = FightSetLoader.Load(jsonLoader, PQ.LaunchOptions.FightWith);
				Logger.Info("Loaded launch fight set '{0}' from '{1}'", PQ.LaunchFight.Id, PQ.LaunchOptions.FightWith);
			}
			catch (Exception ex)
			{
				Logger.Error(ex, "Failed to load launch fight set '{0}'", PQ.LaunchOptions.FightWith);
			}
		}

		Desktop = new Desktop();
		Logger.Info("Myra UI initialized");

		if (!string.IsNullOrWhiteSpace(PQ.LaunchOptions.RestartSaveName))
		{
			Logger.Info("Restarting game from save '{0}' with only the main character", PQ.LaunchOptions.RestartSaveName);
			PQ.RestartFromSave(PQ.LaunchOptions.RestartSaveName);
		}
		else if (!string.IsNullOrWhiteSpace(PQ.LaunchOptions.SaveName))
		{
			Logger.Info("Launching directly into save '{0}'", PQ.LaunchOptions.SaveName);
			PQ.PlaySave(PQ.LaunchOptions.SaveName);
		}
		else
		{
			PQ.ShowScreen(new MainMenu());
		}
	}

	protected override void Update(GameTime gameTime)
	{
		base.Update(gameTime);
	}

	protected override void Draw(GameTime gameTime)
	{
		GraphicsDevice.Clear(Color.Black);
		Desktop?.Render();
		base.Draw(gameTime);
	}
}
