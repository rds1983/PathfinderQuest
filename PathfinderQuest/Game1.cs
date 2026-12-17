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
	private const string HeroAtlasPath = "Atlases/Characters/hero.xmat";
	private const int HeroStartTileX = 9;
	private const int HeroStartTileY = 5;

	private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

	private readonly GraphicsDeviceManager _graphics;
	private SpriteBatch _spriteBatch;
	private AssetManager _assetManager;
	private Desktop _desktop;
	private Camera2D _camera;
	private TileMapRenderer _mapRenderer;
	private HeroSprite _heroSprite;
	private HeroMovement _heroMovement;
	private GameMap _map;
	private Label _statusLabel;
	private string _title;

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

		_map = townMap;
		_title = settings.Title;
		_mapRenderer = new TileMapRenderer(townMap);

		var heroAtlas = _assetManager.LoadTextureRegionAtlas(HeroAtlasPath);
		_heroSprite = new HeroSprite(heroAtlas, townMap.TileSize);
		_heroMovement = new HeroMovement(townMap, HeroStartTileX, HeroStartTileY);

		_camera = new Camera2D(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height)
		{
			Position = new Vector2(townMap.Width * townMap.TileSize / 2f, townMap.Height * townMap.TileSize / 2f),
			Zoom = 2.8f
		};

		_statusLabel = new Label
		{
			Text = settings.Title,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top
		};
		_desktop = new Desktop
		{
			Root = _statusLabel
		};
		Logger.Info("Myra UI initialized");
	}

	protected override void Update(GameTime gameTime)
	{
		var keyboard = Keyboard.GetState();
		var gamePad = GamePad.GetState(PlayerIndex.One);

		if (gamePad.Buttons.Back == ButtonState.Pressed || keyboard.IsKeyDown(Keys.Escape))
			Exit();

		var hasInput = TryGetRequestedFacing(keyboard, gamePad, out var facing);
		_heroMovement.Update(hasInput, facing, (float)gameTime.ElapsedGameTime.TotalSeconds);

		var exit = _map.GetExitAt(_heroMovement.TileX, _heroMovement.TileY);
		_statusLabel.Text = exit is null
			? _title
			: $"{_title} — {exit.Label} ({exit.TargetMapId})";

		base.Update(gameTime);
	}

	private static bool TryGetRequestedFacing(KeyboardState keyboard, GamePadState gamePad, out FacingDirection facing)
	{
		if (keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W) || gamePad.DPad.Up == ButtonState.Pressed || gamePad.ThumbSticks.Left.Y > 0.5f)
		{
			facing = FacingDirection.Up;
			return true;
		}

		if (keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S) || gamePad.DPad.Down == ButtonState.Pressed || gamePad.ThumbSticks.Left.Y < -0.5f)
		{
			facing = FacingDirection.Down;
			return true;
		}

		if (keyboard.IsKeyDown(Keys.Left) || keyboard.IsKeyDown(Keys.A) || gamePad.DPad.Left == ButtonState.Pressed || gamePad.ThumbSticks.Left.X < -0.5f)
		{
			facing = FacingDirection.Left;
			return true;
		}

		if (keyboard.IsKeyDown(Keys.Right) || keyboard.IsKeyDown(Keys.D) || gamePad.DPad.Right == ButtonState.Pressed || gamePad.ThumbSticks.Left.X > 0.5f)
		{
			facing = FacingDirection.Right;
			return true;
		}

		facing = FacingDirection.Down;
		return false;
	}

	protected override void Draw(GameTime gameTime)
	{
		GraphicsDevice.Clear(Color.Black);

		_spriteBatch.Begin(transformMatrix: _camera.GetViewMatrix(), samplerState: SamplerState.PointClamp);
		_mapRenderer.Draw(_spriteBatch);
		_heroSprite.Draw(_spriteBatch, _heroMovement.Position, _heroMovement.Animation);
		_spriteBatch.End();

		_desktop.Render();
		base.Draw(gameTime);
	}
}
