using AssetManagementBase;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;
using Myra.Graphics2D.UI.Styles;
using NLog;
using PathfinderQuest.Data;
using PathfinderQuest.Model;
using PathfinderQuest.Rendering;
using PathfinderQuest.UI;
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
	private readonly GameLaunchOptions _launchOptions;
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
	private GameData _gameData;
	private SaveSlotStore _slotStore;
	private CharacterCreationState _creationState;
	private int _selectedSlot;
	private bool _inGame;
	private PathfinderCharacter _playerCharacter;
	private Party _party;
	private CharacterBuildRequest _currentBuildRequest;
	private string _message = string.Empty;
	private float _messageTimeRemaining;
	private bool _interactWasPressed;
	private PartyScreen _partyScreen;
	private bool _partyKeyWasPressed;
	private bool _escapeWasPressed;
	private bool _suppressExitUntilEscapeReleased;

	public Game1(GameLaunchOptions launchOptions)
	{
		_launchOptions = launchOptions ?? GameLaunchOptions.Parse(Array.Empty<string>());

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
		_gameData = gameData;
		var settings = gameData.Settings;
		Window.Title = settings.Title;
		Logger.Info("Loaded game settings: title='{0}', maxPartySize={1}", settings.Title, settings.MaxPartySize);

		var assetsRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "Binary");
		AMBConfiguration.Logger = message => Logger.Debug(message);
		_assetManager = AssetManager.CreateFileAssetManager(assetsRoot);
		Logger.Info("XNAssets asset manager root: {0}", assetsRoot);

		MyraEnvironment.Game = this;
		MyraAssets.DefaultAssetManager = _assetManager;
		Stylesheet.Current = _assetManager.LoadStylesheet("UI/styles.xmms");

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

		_slotStore = new SaveSlotStore(Path.Combine(AppContext.BaseDirectory, "Saves"));
		_desktop = new Desktop();
		Logger.Info("Myra UI initialized");

		if (_launchOptions.SlotIndex > 0)
		{
			Logger.Info("Launching directly into game slot {0}", _launchOptions.SlotIndex);
			OnSlotSelected(_launchOptions.SlotIndex);
		}
		else
		{
			ShowMainMenu();
		}
	}

	private void ShowScreen(Widget root)
	{
		_desktop.Root = root;
	}

	private void ShowMainMenu()
	{
		var screen = new MainMenu();
		screen.PlaySelected += ShowSlotSelect;
		screen.OptionsSelected += ShowOptions;
		screen.QuitSelected += Exit;
		ShowScreen(screen);
	}

	private void ShowOptions()
	{
		var screen = new OptionsScreen();
		screen.BackSelected += ShowMainMenu;
		ShowScreen(screen);
	}

	private void ShowSlotSelect()
	{
		var screen = new SlotSelectScreen(_slotStore, _gameData);
		screen.SlotSelected += OnSlotSelected;
		screen.BackSelected += ShowMainMenu;
		ShowScreen(screen);
	}

	private void OnSlotSelected(int slot)
	{
		_selectedSlot = slot;

		if (_slotStore.IsUsed(slot))
		{
			try
			{
				var slotData = _slotStore.LoadData(slot);
				_currentBuildRequest = slotData.Character;
				var character = CharacterBuilder.Create(_gameData, slotData.Character);
				StartGame(character, slotData.Companions);
			}
			catch (Exception ex)
			{
				Logger.Error(ex, "Failed to load save slot {0}", slot);
				ShowSlotSelect();
			}
			return;
		}

		_creationState = new CharacterCreationState(_gameData);
		ShowCharacterCreation();
	}

	private void ShowCharacterCreation()
	{
		var screen = new CharacterCreationScreen(_creationState, ShowSlotSelect, OnCharacterCreated);
		ShowScreen(screen);
	}

	private void OnCharacterCreated(PathfinderCharacter character)
	{
		_currentBuildRequest = _creationState.BuildRequest();
		_slotStore.Save(_selectedSlot, _currentBuildRequest);
		Logger.Info(
			"Created hero '{0}': {1} {2} {3}, level {4}, HP {5}, AC {6}",
			character.Name,
			character.Ancestry.Name,
			character.Heritage.Name,
			character.Class.Name,
			character.Level,
			character.MaxHitPoints,
			character.ArmorClass);
		StartGame(character, Array.Empty<string>());
	}

	private void StartGame(PathfinderCharacter character, IReadOnlyList<string> companionIds)
	{
		_playerCharacter = character;
		_party = new Party(_gameData.Settings.MaxPartySize);
		_party.AddHero(character);

		foreach (var companionId in companionIds)
		{
			var definition = _gameData.Companions.FirstOrDefault(companion => companion.Id == companionId);
			if (definition is null)
			{
				Logger.Warn("Ignoring unknown companion '{0}' from save slot {1}", companionId, _selectedSlot);
				continue;
			}

			try
			{
				var companion = CompanionBuilder.Create(_gameData, definition);
				_party.TryRecruit(companion, definition.Id);
			}
			catch (Exception ex)
			{
				Logger.Error(ex, "Failed to restore companion '{0}' from save slot {1}", companionId, _selectedSlot);
			}
		}

		_inGame = true;
		_statusLabel.Text = $"{_title} — {character.Name}";
		_desktop.Root = _statusLabel;
		Logger.Info(
			"Started game in slot {0} with hero '{1}' ({2} {3}, level {4}); party {5}/{6}",
			_selectedSlot,
			character.Name,
			character.Ancestry.Name,
			character.Class.Name,
			character.Level,
			_party.Members.Count,
			_party.MaxSize);

		if (_launchOptions.OpenParty)
			OpenPartyScreen();
	}

	protected override void Update(GameTime gameTime)
	{
		var keyboard = Keyboard.GetState();
		var gamePad = GamePad.GetState(PlayerIndex.One);

		if (!_inGame)
		{
			base.Update(gameTime);
			return;
		}

		var partyKeyPressed = keyboard.IsKeyDown(Keys.P) || gamePad.Buttons.Y == ButtonState.Pressed;
		var escapePressed = keyboard.IsKeyDown(Keys.Escape) || gamePad.Buttons.Back == ButtonState.Pressed;

		if (_partyScreen is not null)
		{
			var closePressed = (partyKeyPressed && !_partyKeyWasPressed) ||
				(escapePressed && !_escapeWasPressed);
			if (closePressed)
			{
				if (escapePressed)
					_suppressExitUntilEscapeReleased = true;
				ClosePartyScreen();
			}

			_partyKeyWasPressed = partyKeyPressed;
			_escapeWasPressed = escapePressed;
			base.Update(gameTime);
			return;
		}

		if (escapePressed)
		{
			if (!_suppressExitUntilEscapeReleased)
			{
				Exit();
				return;
			}
		}
		else
		{
			_suppressExitUntilEscapeReleased = false;
		}

		if (partyKeyPressed && !_partyKeyWasPressed)
		{
			OpenPartyScreen();
			_partyKeyWasPressed = true;
			_escapeWasPressed = escapePressed;
			base.Update(gameTime);
			return;
		}

		_partyKeyWasPressed = partyKeyPressed;
		_escapeWasPressed = escapePressed;

		var deltaSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
		var hasInput = TryGetRequestedFacing(keyboard, gamePad, out var facing);
		_heroMovement.Update(hasInput, facing, deltaSeconds);

		var interactPressed = keyboard.IsKeyDown(Keys.E) || keyboard.IsKeyDown(Keys.Space) ||
			gamePad.Buttons.A == ButtonState.Pressed;
		if (interactPressed && !_interactWasPressed)
			TryInteract();
		_interactWasPressed = interactPressed;

		if (_messageTimeRemaining > 0f)
			_messageTimeRemaining = Math.Max(0f, _messageTimeRemaining - deltaSeconds);

		UpdateStatusLabel();

		base.Update(gameTime);
	}

	private void TryInteract()
	{
		if (_heroMovement.IsMoving || _party is null)
			return;

		var (dx, dy) = FacingDelta(_heroMovement.Animation.Facing);
		var npc = _map.GetNpcAt(_heroMovement.TileX + dx, _heroMovement.TileY + dy);
		if (npc is null)
			return;

		if (string.IsNullOrWhiteSpace(npc.CompanionId))
		{
			ShowMessage($"{npc.Name}: {npc.Dialogue}");
			return;
		}

		var definition = _gameData.Companions.FirstOrDefault(companion => companion.Id == npc.CompanionId);
		if (definition is null)
		{
			ShowMessage($"{npc.Name}: {npc.Dialogue}");
			return;
		}

		if (_party.HasCompanion(definition.Id))
		{
			ShowMessage($"{npc.Name}: {npc.Dialogue}");
			return;
		}

		if (_party.IsFull)
		{
			ShowMessage($"The party is full ({_party.MaxSize} members) — {npc.Name} cannot join.");
			return;
		}

		var companion = CompanionBuilder.Create(_gameData, definition);
		if (_party.TryRecruit(companion, definition.Id))
		{
			ShowMessage($"{companion.Name} joins the party! \"{definition.RecruitDialogue}\"");
			SavePartyState();
			Logger.Info(
				"Recruited companion '{0}' ({1} {2}); party {3}/{4}",
				companion.Name,
				companion.Ancestry.Name,
				companion.Class.Name,
				_party.Members.Count,
				_party.MaxSize);
		}
	}

	private void OpenPartyScreen()
	{
		_partyScreen = new PartyScreen(_party);
		_partyScreen.CloseRequested += ClosePartyScreen;
		_partyScreen.PartyChanged += SavePartyState;
		_desktop.Root = _partyScreen;
	}

	private void ClosePartyScreen()
	{
		_partyScreen = null;
		_desktop.Root = _statusLabel;
		UpdateStatusLabel();
	}

	private void SavePartyState()
	{
		if (_currentBuildRequest is null)
			return;

		_slotStore.Save(_selectedSlot, new SaveSlotData
		{
			Character = _currentBuildRequest,
			Companions = _party.CompanionIds.ToArray()
		});
	}

	private void ShowMessage(string message)
	{
		_message = message;
		_messageTimeRemaining = 4f;
	}

	private void UpdateStatusLabel()
	{
		if (_messageTimeRemaining > 0f && !string.IsNullOrEmpty(_message))
		{
			_statusLabel.Text = _message;
			return;
		}

		var exit = _map.GetExitAt(_heroMovement.TileX, _heroMovement.TileY);
		var locationTitle = _playerCharacter is null ? _title : $"{_title} — {_playerCharacter.Name}";
		var partyText = _party is null ? string.Empty : $" | Party {_party.Members.Count}/{_party.MaxSize} | P: Party";
		_statusLabel.Text = exit is null
			? $"{locationTitle}{partyText}"
			: $"{locationTitle}{partyText} | {exit.Label} → {exit.TargetMapId}";
	}

	private static (int Dx, int Dy) FacingDelta(FacingDirection facing)
	{
		return facing switch
		{
			FacingDirection.Down => (0, 1),
			FacingDirection.Left => (-1, 0),
			FacingDirection.Right => (1, 0),
			FacingDirection.Up => (0, -1),
			_ => (0, 0)
		};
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
		if (!_inGame)
		{
			GraphicsDevice.Clear(new Color(18, 22, 38));
			_desktop.Render();
			base.Draw(gameTime);
			return;
		}

		GraphicsDevice.Clear(Color.Black);

		_spriteBatch.Begin(transformMatrix: _camera.GetViewMatrix(), samplerState: SamplerState.PointClamp);
		_mapRenderer.Draw(_spriteBatch);
		_heroSprite.Draw(_spriteBatch, _heroMovement.Position, _heroMovement.Animation);
		_spriteBatch.End();

		_desktop.Render();
		base.Draw(gameTime);
	}
}
