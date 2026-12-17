using AssetManagementBase;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;
using NLog;
using PathfinderQuest.Data;
using PathfinderQuest.Rendering;

namespace PathfinderQuest;

public class Game1 : Game
{
	private const int WindowWidth = 1900;
	private const int WindowHeight = 1200;
	private const int TargetUpdatesPerSecond = 60;
	private const int TileSize = 32;
	private const int DemoTileColumns = 10;
	private const int DemoTileRows = 6;

	private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

	private readonly GraphicsDeviceManager _graphics;
	private SpriteBatch _spriteBatch;
	private AssetManager _assetManager;
	private Desktop _desktop;
	private Camera2D _camera;
	private Texture2D _tileTexture;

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

		var jsonLoader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		var settings = jsonLoader.LoadCategory<GameSettings>("Config").Single();
		Window.Title = settings.Title;
		Logger.Info("Loaded game settings: title='{0}', maxPartySize={1}", settings.Title, settings.MaxPartySize);

		var assetsRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "Binary");
		AMBConfiguration.Logger = message => Logger.Debug(message);
		_assetManager = AssetManager.CreateFileAssetManager(assetsRoot);
		Logger.Info("XNAssets asset manager root: {0}", assetsRoot);

		_tileTexture = _assetManager.LoadTexture2D(GraphicsDevice, "Images/Tiles/placeholder-tiles.png");
		_camera = new Camera2D(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height)
		{
			Position = new Vector2(DemoTileColumns * TileSize / 2f, DemoTileRows * TileSize / 2f),
			Zoom = 2f
		};

		MyraEnvironment.Game = this;
		MyraAssets.DefaultAssetManager = _assetManager;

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
		for (var y = 0; y < DemoTileRows; y++)
		{
			for (var x = 0; x < DemoTileColumns; x++)
			{
				var tileIndex = (x + y) % 2 == 0 ? 0 : 1;
				var source = new Rectangle(tileIndex * TileSize, 0, TileSize, TileSize);
				_spriteBatch.Draw(_tileTexture, new Vector2(x * TileSize, y * TileSize), source, Color.White);
			}
		}
		_spriteBatch.End();

		_desktop.Render();
		base.Draw(gameTime);
	}
}
