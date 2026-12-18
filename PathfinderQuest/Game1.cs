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
	private (int X, int Y) _lastProcessedTile;
	private EncounterScreen _encounterScreen;
	private bool _encounterDismissWasPressed;
	private Widget _serviceScreen;
	private bool _serviceDismissWasPressed;
	private MapEnemyController _enemyController;
	private MapEnemyActor _hoveredEnemy;
	private Label _enemyTooltipAnchor;
	private readonly HashSet<string> _triggeredScriptedEncounters = new(StringComparer.Ordinal);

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
		MapResolver.Resolve(gameData.Maps, gameData.Encounters, gameData.Shops, _assetManager);
		foreach (var map in gameData.Maps)
			Logger.Info("Loaded map '{0}' ({1}x{2}, tile size {3})", map.Name, map.Width, map.Height, map.TileSize);

		var townMap = gameData.Maps.Single(map => map.Id == FirstTownMapId);
		_map = townMap;
		_title = settings.Title;
		_mapRenderer = new TileMapRenderer(townMap);

		var heroAtlas = _assetManager.LoadTextureRegionAtlas(HeroAtlasPath);
		_heroSprite = new HeroSprite(heroAtlas, townMap.TileSize);
		_heroMovement = new HeroMovement(townMap, HeroStartTileX, HeroStartTileY);
		_enemyController = new MapEnemyController(townMap);
		_lastProcessedTile = (HeroStartTileX, HeroStartTileY);

		_camera = new Camera2D(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height)
		{
			Position = new Vector2(townMap.Width * townMap.TileSize / 2f, townMap.Height * townMap.TileSize / 2f),
			Zoom = GetCameraZoom(townMap.Kind)
		};

		_statusLabel = new Label
		{
			Text = settings.Title,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top
		};

		_slotStore = new SaveSlotStore(Path.Combine(AppContext.BaseDirectory, "Saves"));
		_desktop = new Desktop();
		_enemyTooltipAnchor = new Label();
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
		_lastProcessedTile = (_heroMovement.TileX, _heroMovement.TileY);
		_enemyController = new MapEnemyController(_map);
		_triggeredScriptedEncounters.Clear();
		ClearEnemyHover();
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

		if (!string.IsNullOrWhiteSpace(_launchOptions.EncounterId))
		{
			var launchEncounter = _gameData.Encounters.FirstOrDefault(encounter => encounter.Id == _launchOptions.EncounterId);
			if (launchEncounter is not null)
				OpenEncounterScreen(launchEncounter, null);
			else
				Logger.Warn("Launch option requested unknown encounter '{0}'", _launchOptions.EncounterId);
		}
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
		var encounterDismissPressed = keyboard.IsKeyDown(Keys.Enter) || keyboard.IsKeyDown(Keys.Space) ||
			keyboard.IsKeyDown(Keys.E) || escapePressed ||
			gamePad.Buttons.A == ButtonState.Pressed || gamePad.Buttons.B == ButtonState.Pressed;

		if (_encounterScreen is not null)
		{
			if (encounterDismissPressed && !_encounterDismissWasPressed)
			{
				if (escapePressed)
					_suppressExitUntilEscapeReleased = true;
				CloseEncounterScreen();
			}

			_encounterDismissWasPressed = encounterDismissPressed;
			_partyKeyWasPressed = partyKeyPressed;
			_escapeWasPressed = escapePressed;
			base.Update(gameTime);
			return;
		}

		_encounterDismissWasPressed = encounterDismissPressed;

		if (_serviceScreen is not null)
		{
			if (encounterDismissPressed && !_serviceDismissWasPressed)
			{
				if (escapePressed)
					_suppressExitUntilEscapeReleased = true;
				CloseServiceScreen();
			}

			_serviceDismissWasPressed = encounterDismissPressed;
			_partyKeyWasPressed = partyKeyPressed;
			_escapeWasPressed = escapePressed;
			base.Update(gameTime);
			return;
		}

		_serviceDismissWasPressed = encounterDismissPressed;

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

		var currentTile = (X: _heroMovement.TileX, Y: _heroMovement.TileY);
		var transitioned = false;
		if (currentTile != _lastProcessedTile)
		{
			_lastProcessedTile = currentTile;
			transitioned = HandleTileEntry(currentTile.X, currentTile.Y);
		}

		var interactPressed = keyboard.IsKeyDown(Keys.E) || keyboard.IsKeyDown(Keys.Space) ||
			gamePad.Buttons.A == ButtonState.Pressed;
		if (!transitioned && interactPressed && !_interactWasPressed)
			TryInteract();
		_interactWasPressed = interactPressed;

		if (_messageTimeRemaining > 0f)
			_messageTimeRemaining = Math.Max(0f, _messageTimeRemaining - deltaSeconds);

		UpdateStatusLabel();
		if (_encounterScreen is null && _partyScreen is null && _serviceScreen is null)
		{
			_enemyController.Update(_heroMovement.TileX, _heroMovement.TileY, deltaSeconds);
			var contactingEnemy = _enemyController.GetActorAt(_heroMovement.TileX, _heroMovement.TileY);
			if (contactingEnemy is not null)
			{
				_enemyController.Remove(contactingEnemy);
				OpenEncounterScreen(contactingEnemy.Definition.Encounter, null);
			}
			else
			{
				UpdateEnemyTooltip();
			}
		}

		base.Update(gameTime);
	}

	private bool HandleTileEntry(int tileX, int tileY)
	{
		var door = _map.GetDoorAt(tileX, tileY);
		if (door is not null)
			return TravelTo(door.TargetMap, door.TargetTileX, door.TargetTileY, $"door '{door.Id}' ({door.Label})");

		var exit = _map.GetExitAt(tileX, tileY);
		if (exit is not null)
			return TravelTo(exit.TargetMap, exit.TargetTileX, exit.TargetTileY, $"exit '{exit.Id}' ({exit.Label})");

		var mapEnemy = _enemyController.GetActorAt(tileX, tileY);
		if (mapEnemy is not null)
		{
			_enemyController.Remove(mapEnemy);
			OpenEncounterScreen(mapEnemy.Definition.Encounter, null);
			return true;
		}

		var trigger = _map.GetTriggerAt(tileX, tileY);
		if (trigger is not null)
		{
			var triggerKey = $"{_map.Id}:{trigger.Id}";
			if (trigger.Encounter is not null && _triggeredScriptedEncounters.Add(triggerKey))
			{
				OpenEncounterScreen(trigger.Encounter, trigger.Message);
				return true;
			}

			if (!string.IsNullOrWhiteSpace(trigger.Message))
				ShowMessage(trigger.Message);
			return true;
		}

		return false;
	}

	private void OpenEncounterScreen(EncounterDefinition encounter, string introMessage)
	{
		ClearEnemyHover();
		_encounterScreen = new EncounterScreen(encounter, introMessage);
		_encounterScreen.ContinueRequested += CloseEncounterScreen;
		_desktop.Root = _encounterScreen;
		Logger.Info("Encounter '{0}' started on map '{1}'", encounter.Id, _map.Id);
	}

	private void CloseEncounterScreen()
	{
		_encounterScreen = null;
		_desktop.Root = _statusLabel;
		UpdateStatusLabel();
	}

	private bool TravelTo(GameMap targetMap, int tileX, int tileY, string via)
	{
		if (targetMap is null)
		{
			Logger.Warn("Cannot travel via {0}: target map reference is unresolved.", via);
			ShowMessage("Cannot travel — destination is unknown.");
			return false;
		}

		if (targetMap.IsSolid(tileX, tileY))
		{
			Logger.Warn("Cannot travel via {0}: target tile ({1},{2}) on map '{3}' is solid.", via, tileX, tileY, targetMap.Id);
			ShowMessage($"Cannot enter '{targetMap.Name}' — destination is blocked.");
			return false;
		}

		var fromMapId = _map.Id;
		ClearEnemyHover();
		_map = targetMap;
		_mapRenderer = new TileMapRenderer(targetMap);
		_enemyController = new MapEnemyController(targetMap);
		_heroMovement.Teleport(targetMap, tileX, tileY);
		_camera.Position = new Vector2(
			targetMap.Width * targetMap.TileSize / 2f,
			targetMap.Height * targetMap.TileSize / 2f);
		_camera.Zoom = GetCameraZoom(targetMap.Kind);
		_lastProcessedTile = (tileX, tileY);
		_message = string.Empty;
		_messageTimeRemaining = 0f;
		Logger.Info(
			"Transitioned from map '{0}' to '{1}' at ({2},{3}) via {4}",
			fromMapId,
			targetMap.Id,
			tileX,
			tileY,
			via);
		return true;
	}

	private void TryInteract()
	{
		if (_heroMovement.IsMoving || _party is null)
			return;

		var mapLocation = _map.GetLocationAt(_heroMovement.TileX, _heroMovement.TileY);
		if (mapLocation is not null)
		{
			TravelTo(mapLocation.TargetMap, mapLocation.TargetTileX, mapLocation.TargetTileY, $"location '{mapLocation.Id}' ({mapLocation.Label})");
			return;
		}

		var (dx, dy) = FacingDelta(_heroMovement.Animation.Facing);
		var npc = _map.GetNpcAt(_heroMovement.TileX + dx, _heroMovement.TileY + dy);
		if (npc is null)
		{
			var poi = _map.GetPointOfInterestAt(_heroMovement.TileX + dx, _heroMovement.TileY + dy);
			if (poi is not null)
				ShowMessage($"{poi.Name}: {poi.Description}");
			return;
		}

		if (string.IsNullOrWhiteSpace(npc.CompanionId))
		{
			if (npc.Service == NpcService.Inn)
			{
				OpenInnScreen(npc);
				return;
			}

			if (npc.Service == NpcService.Shop && npc.Shop is not null)
			{
				OpenShopScreen(npc);
				return;
			}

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

	private void OpenInnScreen(MapNpc npc)
	{
		ClearEnemyHover();
		var screen = new InnScreen(npc.Name, npc.Dialogue);
		screen.RestRequested += () =>
		{
			CloseServiceScreen();
			ShowMessage($"You rest at {npc.Name}'s inn. The party wakes fully refreshed.");
			Logger.Info("Rested at inn '{0}' on map '{1}'", npc.Name, _map.Id);
		};
		screen.LeaveRequested += CloseServiceScreen;
		_serviceScreen = screen;
		_serviceDismissWasPressed = true;
		_desktop.Root = screen;
	}

	private void OpenShopScreen(MapNpc npc)
	{
		ClearEnemyHover();
		var screen = new ShopScreen(npc.Shop);
		screen.LeaveRequested += CloseServiceScreen;
		_serviceScreen = screen;
		_serviceDismissWasPressed = true;
		_desktop.Root = screen;
		Logger.Info("Opened shop '{0}' at npc '{1}' on map '{2}'", npc.Shop.Id, npc.Id, _map.Id);
	}

	private void CloseServiceScreen()
	{
		if (_serviceScreen is null)
			return;

		_serviceScreen = null;
		_desktop.Root = _statusLabel;
		UpdateStatusLabel();
	}

	private void OpenPartyScreen()
	{
		ClearEnemyHover();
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

	private void UpdateEnemyTooltip()
	{
		if (_party is null || _map is null)
		{
			ClearEnemyHover();
			return;
		}

		var mouse = Mouse.GetState();
		if (mouse.X < 0 || mouse.Y < 0 || mouse.X >= GraphicsDevice.Viewport.Width || mouse.Y >= GraphicsDevice.Viewport.Height)
		{
			ClearEnemyHover();
			return;
		}

		var world = _camera.ScreenToWorld(new Vector2(mouse.X, mouse.Y));
		var enemy = _enemyController.GetActorAtWorld(world, _map.TileSize);
		if (enemy is null)
		{
			ClearEnemyHover();
			return;
		}

		if (ReferenceEquals(_hoveredEnemy, enemy))
			return;

		_hoveredEnemy = enemy;
		var loreBonus = GetPartySkillBonus(enemy.Definition.Encounter.LoreSkill);
		_enemyTooltipAnchor.Tooltip = EncounterKnowledge.FormatTooltip(enemy.Definition.Encounter, loreBonus);
		_desktop.ShowTooltip(_enemyTooltipAnchor, new Point(mouse.X + 18, mouse.Y + 18));
	}

	private void ClearEnemyHover()
	{
		if (_hoveredEnemy is null)
			return;

		_hoveredEnemy = null;
		_desktop.HideTooltip();
	}

	private static float GetCameraZoom(MapKind kind)
	{
		return kind == MapKind.Overworld ? 1.7f : 2.8f;
	}

	private int GetPartySkillBonus(Skill skill)
	{
		if (_party is null || _party.Members.Count == 0)
			return 0;

		var best = int.MinValue;
		foreach (var member in _party.Members)
			best = Math.Max(best, member.GetSkillBonus(skill));
		return best;
	}

	private void UpdateStatusLabel()
	{
		if (_messageTimeRemaining > 0f && !string.IsNullOrEmpty(_message))
		{
			_statusLabel.Text = _message;
			return;
		}

		var exit = _map.GetExitAt(_heroMovement.TileX, _heroMovement.TileY);
		var mapLocation = _map.GetLocationAt(_heroMovement.TileX, _heroMovement.TileY);
		var locationTitle = _playerCharacter is null
			? _title
			: _map.Kind == MapKind.Overworld
				? $"{_title} — {_playerCharacter.Name} | Overworld — {_map.Name}"
				: $"{_title} — {_playerCharacter.Name} ({_map.Name})";
		var partyText = _party is null ? string.Empty : $" | Party {_party.Members.Count}/{_party.MaxSize} | P: Party";
		var locationHint = mapLocation is null ? string.Empty : $" | Press /c[#FFD700]E/c[#F0EAD6]: Enter {mapLocation.Label}";
		_statusLabel.Text = exit is null
			? $"{locationTitle}{partyText}{locationHint}"
			: $"{locationTitle}{partyText}{locationHint} | {exit.Label} → {exit.TargetMap.Id}";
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
		_mapRenderer.Draw(_spriteBatch, _enemyController.Actors);
		_heroSprite.Draw(_spriteBatch, _heroMovement.Position, _heroMovement.Animation);
		_spriteBatch.End();

		_desktop.Render();
		base.Draw(gameTime);
	}
}
