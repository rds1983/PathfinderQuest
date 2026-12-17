using AssetManagementBase;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;
using NLog;
using PathfinderQuest.Data;
using PathfinderQuest.Rendering;
using PathfinderQuest.World;

namespace PathfinderQuest;

public class Game1 : Game
{
	private const int WindowWidth = 1900;
	private const int WindowHeight = 1200;
	private const int TargetUpdatesPerSecond = 60;
	private const string FirstTownMapId = "first-town";

	private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

	private readonly GraphicsDeviceManager _graphics;
	private SpriteBatch _spriteBatch;
	private AssetManager _assetManager;
	private Desktop _desktop;
	private Camera2D _camera;
	private TileMapRenderer _mapRenderer;

	public Game1()
	{
		_graphics = new GraphicsDeviceManager(this);
		_graphics.PreferredBackBufferWidth = WindowWidth;
		_graphics.PreferredBackBufferHeight = WindowHeight;
		_graphics.SynchronizeWithVerticalRetrace = true;

		IsMouseVisible = true;
		IsFixedTimeStep = true;
		TargetElapsedTime = TimeSpan.FromSeconds(1d / TargetUpdatesPerSecond);
		MaxElapsedTime = TimeSpan.FromMilliseconds(250);
	}

	protected override void Initialize()
	{
		base.Initialize();
	}

	protected override void LoadContent()
	{
		_spriteBatch = new SpriteBatch(GraphicsDevice);

		// Phase 1: load all JSON game data.
		var jsonLoader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		var gameData = GameDataLoader.Load(jsonLoader);
		var settings = gameData.Settings;
		Window.Title = settings.Title;
		Logger.Info("Loaded game settings: title='{0}', maxPartySize={1}", settings.Title, settings.MaxPartySize);

		var assetsRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "Binary");
		AMBConfiguration.Logger = message => Logger.Debug(message);
		_assetManager = AssetManager.CreateFileAssetManager(assetsRoot);
		Logger.Info("XNAssets asset manager root: {0}", assetsRoot);

		MyraEnvironment.Game = this;
		MyraAssets.DefaultAssetManager = _assetManager;

		// Phase 2: resolve references to runtime assets.
		var townMap = gameData.Maps.Single(map => map.Id == FirstTownMapId);
		MapResolver.Resolve(townMap, _assetManager);
		Logger.Info("Loaded map '{0}' ({1}x{2}, tile size {3})", townMap.Name, townMap.Width, townMap.Height, townMap.TileSize);

		_mapRenderer = new TileMapRenderer(townMap);
		_camera = new Camera2D(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height)
		{
			Position = new Vector2(townMap.Width * townMap.TileSize / 2f, townMap.Height * townMap.TileSize / 2f),
			Zoom = 2f
		};

		_desktop = new Desktop
		{
			Root = new Label
			{
				Text = settings.Title,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			}
		};
		Logger.Info("Myra UI initialized");
	}

	protected override void Update(GameTime gameTime)
	{
		if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
			Exit();

		base.Update(gameTime);
	}

	protected override void Draw(GameTime gameTime)
	{
		GraphicsDevice.Clear(Color.Black);

		_spriteBatch.Begin(transformMatrix: _camera.GetViewMatrix(), samplerState: SamplerState.PointClamp);
		_mapRenderer.Draw(_spriteBatch);
		_spriteBatch.End();

		_desktop.Render();
		base.Draw(gameTime);
	}
}
