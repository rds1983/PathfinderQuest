using AssetManagementBase;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;
using NLog;

namespace PathfinderQuest;

public class Game1 : Game
{
	private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

	private readonly GraphicsDeviceManager _graphics;
	private SpriteBatch _spriteBatch;
	private AssetManager _assetManager;
	private Desktop _desktop;

	public Game1()
	{
		_graphics = new GraphicsDeviceManager(this);
		IsMouseVisible = true;
	}

	protected override void Initialize()
	{
		base.Initialize();
	}

	protected override void LoadContent()
	{
		_spriteBatch = new SpriteBatch(GraphicsDevice);

		var assetsRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "Binary");
		AMBConfiguration.Logger = message => Logger.Debug(message);
		_assetManager = AssetManager.CreateFileAssetManager(assetsRoot);
		Logger.Info("XNAssets asset manager root: {0}", assetsRoot);

		MyraEnvironment.Game = this;
		MyraAssets.DefaultAssetManager = _assetManager;

		_desktop = new Desktop
		{
			Root = new Label
			{
				Text = "Pathfinder Quest",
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
		_desktop.Render();
		base.Draw(gameTime);
	}
}
