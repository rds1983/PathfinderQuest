using System;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using PathfinderQuest.Data;
using PathfinderQuest.Model;
using PathfinderQuest.Rendering;

namespace PathfinderQuest.UI
{
	public partial class GameView
	{
		private const string HearthglenMapId = "hearthglen";
		private const int HeroStartTileX = 9;
		private const int HeroStartTileY = 5;

		private readonly string _title;
		private readonly Stopwatch _stopwatch = new();
		private readonly GameScreen _gameScreen;
		private readonly QuestNotificationsWidget _questNotifications;

		private Camera2D _camera;
		private HeroMovement _heroMovement;
		private GameMap _map;
		private MapEnemyController _enemyController;
		private MapEnemyActor _hoveredEnemy;
		private Label _enemyTooltipAnchor;
		private Widget _overlay;
		private MapNpc _pendingCompanionRecruit;
		private string _message = string.Empty;
		private float _messageTimeRemaining;
		private bool _interactWasPressed;
		private bool _walkTalkTriggered;
		private bool _partyKeyWasPressed;
		private bool _journalKeyWasPressed;
		private bool _saveKeyWasPressed;
		private HashSet<string> _openedLootPoints = new(StringComparer.Ordinal);
		private bool _escapeWasPressed;
		private bool _overlayDismissWasPressed;
		private bool _suppressExitUntilEscapeReleased;
		private (int X, int Y) _lastProcessedTile;
		private TimeSpan _lastUpdateTime;

		public GameView()
		{
			if (PQ.Party is null || PQ.PlayerCharacter is null)
				throw new InvalidOperationException("No active game session.");
			_title = PQ.Data.Settings.Title;

			BuildUI();
			_questNotifications = new QuestNotificationsWidget();
			Widgets.Add(_questNotifications);
			AcceptsKeyboardFocus = true;

			_map = PQ.Data.Maps.FirstOrDefault(map => map.Id == PQ.PendingMapId)
				?? PQ.Data.Maps.Single(map => map.Id == HearthglenMapId);
			var startX = PQ.PendingTileX;
			var startY = PQ.PendingTileY;
			if (!IsWalkable(_map, startX, startY))
			{
				if (_map.Id == HearthglenMapId && IsWalkable(_map, HeroStartTileX, HeroStartTileY))
				{
					startX = HeroStartTileX;
					startY = HeroStartTileY;
				}
				else
				{
					(startX, startY) = FindFirstWalkableTile(_map);
				}
			}

			_camera = new Camera2D(PQ.GraphicsDevice.Viewport.Width, PQ.GraphicsDevice.Viewport.Height)
			{
				Position = new Vector2(_map.Width * _map.TileSize / 2f, _map.Height * _map.TileSize / 2f),
				Zoom = GetCameraZoom(_map.Kind)
			};
			_heroMovement = new HeroMovement(_map, startX, startY);
			_heroMovement.Animation.SetFacing(PQ.PendingFacing);
			_openedLootPoints = new HashSet<string>(PQ.PendingOpenedLootPoints ?? Array.Empty<string>(), StringComparer.Ordinal);
			_enemyController = new MapEnemyController(_map);
			_lastProcessedTile = (startX, startY);
			_enemyTooltipAnchor = new Label();

			_gameScreen = new GameScreen
			{
				Camera = _camera,
				Map = _map,
				HeroMovement = _heroMovement,
				HeroAtlas = PQ.HeroAtlas,
				Enemies = _enemyController.Actors,
				QuestMarkerRegion = PQ.BattleAtlas is not null && PQ.BattleAtlas.Regions.TryGetValue("quest-marker", out var markerRegion)
					? markerRegion
					: null,
				QuestMarkerGlowRegion = PQ.BattleAtlas is not null && PQ.BattleAtlas.Regions.TryGetValue("quest-marker-glow", out var glowRegion)
					? glowRegion
					: null
			};
			_worldHost.Widgets.Add(_gameScreen);

			UpdateStatusLabel();

			_stopwatch.Start();
			_lastUpdateTime = _stopwatch.Elapsed;

			IReadOnlyList<string> initialQuestUpdates = null;
			if (!PQ.RestoredFromSave)
				initialQuestUpdates = PQ.QuestLog?.NotifyMapEntered(_map);
			if (initialQuestUpdates is not null && initialQuestUpdates.Count > 0)
			{
				foreach (var update in initialQuestUpdates)
					PQ.LogInfo("{0}", update);
			}
		}

		public void OpenLaunchOverlays()
		{
			if (PQ.LaunchOptions.OpenParty)
				OpenPartyScreen();

			if (PQ.LaunchOptions.OpenJournal)
				OpenJournalScreen();

			if (!string.IsNullOrWhiteSpace(PQ.LaunchOptions.EncounterId))
			{
				var launchEncounter = PQ.Data.Encounters.FirstOrDefault(encounter => encounter.Id == PQ.LaunchOptions.EncounterId);
				if (launchEncounter is not null)
					OpenEncounterScreen(launchEncounter, null);
				else
					PQ.LogWarn("Launch option requested unknown encounter '{0}'", PQ.LaunchOptions.EncounterId);
			}

			if (!string.IsNullOrWhiteSpace(PQ.LaunchOptions.DialogueId))
			{
				var launchDialogue = PQ.Data.Dialogues.FirstOrDefault(dialogue => dialogue.Id == PQ.LaunchOptions.DialogueId);
				if (launchDialogue is not null)
				{
					OpenOverlay(new DialogueScreen(launchDialogue));
					PQ.LogInfo("Opened dialogue preview '{0}'", launchDialogue.Id);
				}
				else
				{
					PQ.LogWarn("Launch option requested unknown dialogue '{0}'", PQ.LaunchOptions.DialogueId);
				}
			}

			if (!string.IsNullOrWhiteSpace(PQ.LaunchOptions.ShopId))
			{
				var launchShop = PQ.Data.Shops.FirstOrDefault(shop => shop.Id == PQ.LaunchOptions.ShopId);
				if (launchShop is not null)
				{
					OpenOverlay(new ShopScreen(launchShop));
					PQ.LogInfo("Opened shop preview '{0}'", launchShop.Id);
				}
				else
				{
					PQ.LogWarn("Launch option requested unknown shop '{0}'", PQ.LaunchOptions.ShopId);
				}
			}

			if (PQ.LaunchFight is not null)
			{
				BeginCombat(PQ.LaunchFight, null, awardRewards: false);
				PQ.LogInfo("Opened launch fight set '{0}'", PQ.LaunchFight.Id);
			}

			if (_overlay is null && ReferenceEquals(PQ.Desktop.Root, this))
				OpenPendingLevelUp();
		}

		private void BeginCombat(EncounterDefinition encounter, string introMessage, bool awardRewards = true)
		{
			var engine = EncounterCombatFactory.Create(encounter, PQ.Party.Members, PQ.Data);
			PQ.Desktop.Root = new CombatScreen(encounter, introMessage, engine, this, awardRewards);
		}

		internal void ResumeAfterCombat()
		{
			PQ.Desktop.Root = this;
			PQ.GameView = this;
			ClearEnemyHover();
			_lastUpdateTime = _stopwatch.Elapsed;
			UpdateStatusLabel();
			OpenPendingLevelUp();
		}

		private void OpenPendingLevelUp()
		{
			if (_overlay is not null || PQ.Party is null)
				return;

			if (PQ.Party.Members.Any(member => member.PendingFeatChoices > 0 || member.PendingAbilityChoices > 0))
				OpenOverlay(new LevelUpScreen());
		}

		public override void InternalRender(RenderContext context)
		{
			var now = _stopwatch.Elapsed;
			var deltaSeconds = (float)(now - _lastUpdateTime).TotalSeconds;
			_lastUpdateTime = now;
			if (deltaSeconds < 0f)
				deltaSeconds = 0f;
			if (deltaSeconds > 0.25f)
				deltaSeconds = 0.25f;

			UpdateGame(deltaSeconds);
			if (_overlay is null)
			{
				_questNotifications.Update(deltaSeconds);
				FlushQuestNotifications();
			}

			base.InternalRender(context);
		}

		private void FlushQuestNotifications()
		{
			if (PQ.QuestLog is null)
				return;
			foreach (var notification in PQ.QuestLog.DrainNotifications())
				_questNotifications.Enqueue(notification);
		}

		private void UpdateGame(float deltaSeconds)
		{
			var keyboard = Keyboard.GetState();
			var gamePad = GamePad.GetState(PlayerIndex.One);

			var partyKeyPressed = keyboard.IsKeyDown(Keys.P) || gamePad.Buttons.Y == ButtonState.Pressed;
			var journalKeyPressed = keyboard.IsKeyDown(Keys.J) || gamePad.Buttons.X == ButtonState.Pressed;
			var saveKeyPressed = keyboard.IsKeyDown(Keys.F5);
			var escapePressed = keyboard.IsKeyDown(Keys.Escape) || gamePad.Buttons.Back == ButtonState.Pressed;
			var dismissPressed = keyboard.IsKeyDown(Keys.Enter) || keyboard.IsKeyDown(Keys.Space) ||
				keyboard.IsKeyDown(Keys.E) || escapePressed ||
				gamePad.Buttons.A == ButtonState.Pressed || gamePad.Buttons.B == ButtonState.Pressed;

			if (_overlay is null && PQ.Desktop.HasModalWidget)
			{
				_partyKeyWasPressed = partyKeyPressed;
				_journalKeyWasPressed = journalKeyPressed;
				_saveKeyWasPressed = saveKeyPressed;
				_escapeWasPressed = escapePressed;
				_overlayDismissWasPressed = dismissPressed;
				return;
			}

			if (_overlay is not null)
			{
				if (_overlay is JournalScreen)
				{
					var closePressed = (journalKeyPressed && !_journalKeyWasPressed) ||
						(escapePressed && !_escapeWasPressed) ||
						(dismissPressed && !_overlayDismissWasPressed);
					if (closePressed)
					{
						if (escapePressed)
							_suppressExitUntilEscapeReleased = true;
						CloseOverlay();
					}

					_journalKeyWasPressed = journalKeyPressed;
					_overlayDismissWasPressed = dismissPressed;
					_partyKeyWasPressed = partyKeyPressed;
					_escapeWasPressed = escapePressed;
					return;
				}

				if (_overlay is DialogueScreen dialogue)
				{
					var advancePressed = keyboard.IsKeyDown(Keys.Enter) || keyboard.IsKeyDown(Keys.Space) ||
						keyboard.IsKeyDown(Keys.E) || gamePad.Buttons.A == ButtonState.Pressed;
					var dialogueClosePressed = escapePressed || gamePad.Buttons.B == ButtonState.Pressed;
					if (dialogueClosePressed && !_escapeWasPressed)
					{
						if (escapePressed)
							_suppressExitUntilEscapeReleased = true;
						CloseOverlay();
					}
					else if (advancePressed && !_overlayDismissWasPressed)
					{
						dialogue.Advance();
					}

					_overlayDismissWasPressed = advancePressed;
					_escapeWasPressed = dialogueClosePressed;
					_partyKeyWasPressed = partyKeyPressed;
					return;
				}

				if (_overlay is PartyScreen partyScreen)
				{
					var closePressed = (partyKeyPressed && !_partyKeyWasPressed) ||
						(escapePressed && !_escapeWasPressed);
					if (closePressed)
					{
						if (escapePressed && partyScreen.CloseChildIfOpen())
						{
						}
						else
						{
							if (escapePressed)
								_suppressExitUntilEscapeReleased = true;
							CloseOverlay();
						}
					}
				}
				else if (_overlay is LevelUpScreen)
				{
					_partyKeyWasPressed = partyKeyPressed;
					_journalKeyWasPressed = journalKeyPressed;
					_saveKeyWasPressed = saveKeyPressed;
					_escapeWasPressed = escapePressed;
					_overlayDismissWasPressed = dismissPressed;
					return;
				}
				else
				{
					if (dismissPressed && !_overlayDismissWasPressed)
					{
						if (escapePressed)
							_suppressExitUntilEscapeReleased = true;
						CloseOverlay();
					}
					_overlayDismissWasPressed = dismissPressed;
				}

				_partyKeyWasPressed = partyKeyPressed;
				_escapeWasPressed = escapePressed;
				return;
			}

			_overlayDismissWasPressed = dismissPressed;

			if (escapePressed)
			{
				if (!_suppressExitUntilEscapeReleased)
				{
					PQ.Exit();
					return;
				}
			}
			else
			{
				_suppressExitUntilEscapeReleased = false;
			}

			if (partyKeyPressed && !_partyKeyWasPressed)
			{
				_partyKeyWasPressed = true;
				_escapeWasPressed = escapePressed;
				OpenPartyScreen();
				return;
			}

			if (journalKeyPressed && !_journalKeyWasPressed)
			{
				_journalKeyWasPressed = true;
				_partyKeyWasPressed = partyKeyPressed;
				_escapeWasPressed = escapePressed;
				OpenJournalScreen();
				return;
			}

			if (saveKeyPressed && !_saveKeyWasPressed)
			{
				_saveKeyWasPressed = saveKeyPressed;
				OpenSaveGameDialog();
				return;
			}

			_partyKeyWasPressed = partyKeyPressed;
			_journalKeyWasPressed = journalKeyPressed;
			_saveKeyWasPressed = saveKeyPressed;
			_escapeWasPressed = escapePressed;

			var hasInput = TryGetRequestedFacing(keyboard, gamePad, out var facing);
			_heroMovement.Update(hasInput, facing, deltaSeconds);

			if (!hasInput)
			{
				_walkTalkTriggered = false;
			}
			else if (!_heroMovement.IsMoving && !_walkTalkTriggered)
			{
				var (walkDx, walkDy) = FacingDelta(_heroMovement.Animation.Facing);
				var facedNpc = _map.GetNpcAt(_heroMovement.TileX + walkDx, _heroMovement.TileY + walkDy);
				if (facedNpc is not null)
				{
					_walkTalkTriggered = true;
					InteractWithNpc(facedNpc);
					_partyKeyWasPressed = partyKeyPressed;
					_escapeWasPressed = escapePressed;
					return;
				}
			}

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
			if (_overlay is null)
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
				if (trigger.Encounter is not null && !PQ.StoryState.HasTriggered(triggerKey))
				{
					PQ.StoryState.MarkTriggered(triggerKey);
					OpenEncounterScreen(trigger.Encounter, trigger.Message);
					return true;
				}

				if (!string.IsNullOrWhiteSpace(trigger.Message))
					ShowMessage(trigger.Message);
				return true;
			}

			return false;
		}

		private bool TravelTo(GameMap targetMap, int tileX, int tileY, string via)
		{
			if (targetMap is null)
			{
				PQ.LogWarn("Cannot travel via {0}: target map reference is unresolved.", via);
				ShowMessage("Cannot travel — destination is unknown.");
				return false;
			}

			if (targetMap.IsSolid(tileX, tileY))
			{
				PQ.LogWarn("Cannot travel via {0}: target tile ({1},{2}) on map '{3}' is solid.", via, tileX, tileY, targetMap.Id);
				ShowMessage($"Cannot enter '{targetMap.Name}' — destination is blocked.");
				return false;
			}

			var fromMapId = _map.Id;
			ClearEnemyHover();
			_map = targetMap;
			_enemyController = new MapEnemyController(targetMap);
			_gameScreen.Map = _map;
			_gameScreen.Enemies = _enemyController.Actors;
			_heroMovement.Teleport(targetMap, tileX, tileY);
			_camera.Position = new Vector2(
				targetMap.Width * targetMap.TileSize / 2f,
				targetMap.Height * targetMap.TileSize / 2f);
			_camera.Zoom = GetCameraZoom(targetMap.Kind);
			_lastProcessedTile = (tileX, tileY);
			_message = string.Empty;
			_messageTimeRemaining = 0f;
			PQ.LogInfo(
				"Transitioned from map '{0}' to '{1}' at ({2},{3}) via {4}",
				fromMapId,
				targetMap.Id,
				tileX,
				tileY,
				via);

			var questUpdates = PQ.QuestLog?.NotifyMapEntered(targetMap);
			if (questUpdates is not null && questUpdates.Count > 0)
			{
				foreach (var update in questUpdates)
					PQ.LogInfo("{0}", update);
			}
			PQ.SaveGameState();

			var mapScene = SceneTriggerMatcher.FindNextScene(
				PQ.Data.Scripts,
				PQ.StoryState,
				PQ.QuestLog,
				SceneTriggerKind.MapEntered,
				targetMap);
			if (mapScene is not null)
			{
				PQ.ShowScreen(new SceneScreen(mapScene, this));
				return true;
			}

			return true;
		}

		private void TryInteract()
		{
			if (_heroMovement.IsMoving)
				return;

			var mapLocation = _map.GetLocationAt(_heroMovement.TileX, _heroMovement.TileY);
			if (mapLocation is not null)
			{
				TravelTo(mapLocation.TargetMap, mapLocation.TargetTileX, mapLocation.TargetTileY, $"location '{mapLocation.Id}' ({mapLocation.Label})");
				return;
			}

			var (dx, dy) = FacingDelta(_heroMovement.Animation.Facing);
			var npc = _map.GetNpcAt(_heroMovement.TileX + dx, _heroMovement.TileY + dy);
			if (npc is not null)
			{
				InteractWithNpc(npc);
				return;
			}

			var poi = _map.GetPointOfInterestAt(_heroMovement.TileX + dx, _heroMovement.TileY + dy);
			if (poi is not null)
				InspectPointOfInterest(poi);
		}

		private void InspectPointOfInterest(MapPointOfInterest poi)
		{
			var questUpdates = PQ.QuestLog?.NotifyPointOfInterestInspected(_map, poi);
			if (questUpdates is not null)
			{
				foreach (var update in questUpdates)
					PQ.LogInfo("{0}", update);
			}

			if (poi.Gold <= 0 && (poi.LootItems is null || poi.LootItems.Length == 0))
			{
				ShowMessage($"{poi.Name}: {poi.Description}");
				return;
			}

			var key = $"{_map.Id}:{poi.Id}";
			if (!_openedLootPoints.Add(key))
			{
				ShowMessage($"{poi.Name}: Empty — you have already taken everything.");
				return;
			}

			var lootParts = new List<string>();
			if (poi.Gold > 0)
			{
				PQ.Inventory.AddGold(poi.Gold);
				lootParts.Add($"{poi.Gold} sp");
			}

			var lootEntries = new List<ItemEntry>();
			if (poi.LootItems is not null)
			{
				foreach (var item in poi.LootItems)
				{
					if (item is null)
						continue;
					PQ.Inventory.AddItem(item);
					var entry = lootEntries.FirstOrDefault(existing => ReferenceEquals(existing.Item, item) || string.Equals(existing.Item.Id, item.Id, StringComparison.Ordinal));
					if (entry is null)
						lootEntries.Add(new ItemEntry(item, 1));
					else
						entry.Count++;
				}
			}

			foreach (var entry in lootEntries.OrderBy(entry => entry.Item.Name))
				lootParts.Add(entry.Count > 1 ? $"{entry.Count}x {entry.Item.Name}" : entry.Item.Name);

			var summary = string.Join(", ", lootParts);
			ShowMessage($"{poi.Name}: {poi.Description} You find {summary}.");
			PQ.LogInfo("Looted point of interest '{0}' on map '{1}' at ({2},{3}): {4}", poi.Id, _map.Id, poi.TileX, poi.TileY, summary);
			PQ.SaveGameState();
		}

		private void InteractWithNpc(MapNpc npc)
		{
			var completedQuests = AdvanceTalkQuests(npc);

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

				if (npc.Service == NpcService.Temple)
				{
					OpenTempleScreen(npc);
					return;
				}

				ShowNpcDialogue(npc, completedQuests);
				return;
			}

			var party = PQ.Party;
			var definition = PQ.Data.Companions.FirstOrDefault(companion => companion.Id == npc.CompanionId);
			if (definition is null)
			{
				ShowNpcDialogue(npc);
				return;
			}

			if (party.HasCompanion(definition.Id))
			{
				ShowNpcDialogue(npc);
				return;
			}

			if (party.IsFull)
			{
				ShowMessage($"The party is full ({party.MaxSize} members) — {npc.Name} cannot join.");
				return;
			}

			var companion = definition.Character;
			if (companion is null)
			{
				ShowNpcDialogue(npc);
				return;
			}

			if (npc.DialogueScript is not null)
			{
				_pendingCompanionRecruit = npc;
				ShowNpcDialogue(npc);
				return;
			}

			RecruitCompanion(definition);
		}

		private void RecruitPendingCompanion()
		{
			var npc = _pendingCompanionRecruit;
			_pendingCompanionRecruit = null;
			if (npc is null)
				return;

			var definition = PQ.Data.Companions.FirstOrDefault(companion => companion.Id == npc.CompanionId);
			if (definition is null || PQ.Party is null || PQ.Party.HasCompanion(definition.Id))
				return;

			if (PQ.Party.IsFull)
			{
				ShowMessage($"The party is full ({PQ.Party.MaxSize} members) — {npc.Name} cannot join.");
				return;
			}

			RecruitCompanion(definition);
		}

		private void RecruitCompanion(CompanionDefinition definition)
		{
			var party = PQ.Party;
			var companion = definition.Character;
			if (party is null || companion is null)
				return;

			if (!party.TryRecruit(companion, definition.Id))
				return;

			ShowMessage($"{companion.Name} ({definition.Title}) joins the party!");
			PQ.SavePartyState();
			PQ.LogInfo(
				"Recruited companion '{0}' ({1} {2}); party {3}/{4}",
				companion.Name,
				companion.Ancestry.Name,
				companion.Class.Name,
				party.Members.Count,
				party.MaxSize);
		}

		private QuestDefinition[] AdvanceTalkQuests(MapNpc npc)
		{
			var before = PQ.QuestLog?.ActiveQuests.ToArray() ?? Array.Empty<QuestDefinition>();
			var questUpdates = PQ.QuestLog?.NotifyNpcTalked(_map, npc);
			if (questUpdates is null)
				return Array.Empty<QuestDefinition>();
			foreach (var update in questUpdates)
				PQ.LogInfo("{0}", update);
			if (PQ.QuestLog is null)
				return Array.Empty<QuestDefinition>();
			return before.Where(quest => PQ.QuestLog.IsCompleted(quest)).ToArray();
		}

		private void OpenPartyScreen()
		{
			OpenOverlay(new PartyScreen());
		}

		private void OpenJournalScreen()
		{
			OpenOverlay(new JournalScreen());
			PQ.LogInfo("Opened journal");
		}

		private void OpenSaveGameDialog()
		{
			var initialName = string.IsNullOrWhiteSpace(PQ.CurrentSaveName) ? PQ.PlayerCharacter.Name : PQ.CurrentSaveName;
			PQ.ShowSaveNameDialog("Save Game", initialName, saveName =>
			{
				if (PQ.SaveGameStateAs(saveName))
				{
					ShowMessage($"Game saved as '{saveName}'.");
					PQ.LogInfo("Saved game as '{0}'", saveName);
				}
				else
				{
					ShowMessage("Could not save game.");
				}
			});
		}

		private void OpenEncounterScreen(EncounterDefinition encounter, string introMessage)
		{
			var questUpdates = PQ.QuestLog?.NotifyEncounterConfronted(encounter);
			if (questUpdates is not null && questUpdates.Count > 0)
			{
				foreach (var update in questUpdates)
					PQ.LogInfo("{0}", update);
			}
			PQ.SaveGameState();

			BeginCombat(encounter, introMessage);
			PQ.LogInfo("Combat '{0}' started on map '{1}'", encounter.Id, _map.Id);
		}

		private void OpenInnScreen(MapNpc npc)
		{
			OpenOverlay(new InnScreen(npc.Name, npc.Dialogue));
		}

		private void OpenShopScreen(MapNpc npc)
		{
			OpenOverlay(new ShopScreen(npc.Shop));
			PQ.LogInfo("Opened shop '{0}' at npc '{1}' on map '{2}'", npc.Shop.Id, npc.Id, _map.Id);
		}

		private void OpenTempleScreen(MapNpc npc)
		{
			OpenOverlay(new TempleScreen(npc.Name, npc.Dialogue));
		}

		private void ShowNpcDialogue(MapNpc npc, IReadOnlyList<QuestDefinition> completedQuests = null)
		{
			if (PQ.QuestLog is not null)
			{
				var completedGiver = completedQuests?.FirstOrDefault(quest =>
					ReferenceEquals(quest.GiverMap, _map) && ReferenceEquals(quest.GiverNpc, npc));
				if (completedGiver is null && completedQuests is { Count: > 0 } && npc.DialogueScript is not null)
				{
					OpenOverlay(new DialogueScreen(npc.DialogueScript));
					PQ.LogInfo("Opened dialogue '{0}' at npc '{1}' on map '{2}'", npc.DialogueScript.Id, npc.Id, _map.Id);
					return;
				}

				var response = QuestGiverDialogueResolver.Resolve(_map, npc, PQ.QuestLog, completedQuests);
				if (response is not null)
				{
					var portraitId = npc.DialogueScript?.Lines?.FirstOrDefault()?.PortraitId ?? string.Empty;
					var dialogue = new DialogueDefinition
					{
						Id = $"{npc.Id}-quest-state",
						Lines = new[]
						{
							new DialogueLine
							{
								Speaker = npc.Name,
								PortraitId = portraitId,
								Text = response.Text
							}
						}
					};
					OpenOverlay(new DialogueScreen(dialogue));
					PQ.LogInfo("Opened quest-state dialogue for '{0}' at map '{1}'", npc.Id, _map.Id);
					return;
				}
			}

			if (npc.DialogueScript is not null)
			{
				OpenOverlay(new DialogueScreen(npc.DialogueScript));
				PQ.LogInfo("Opened dialogue '{0}' at npc '{1}' on map '{2}'", npc.DialogueScript.Id, npc.Id, _map.Id);
				return;
			}

			ShowMessage($"{npc.Name}: {npc.Dialogue}");
		}

		private void OpenOverlay(Widget overlay)
		{
			if (_overlay is not null)
				return;

			ClearEnemyHover();
			overlay.IsModal = true;
			overlay.HorizontalAlignment = HorizontalAlignment.Stretch;
			overlay.VerticalAlignment = VerticalAlignment.Stretch;
			_overlay = overlay;
			_overlayDismissWasPressed = true;
			PQ.Desktop.Widgets.Add(overlay);
		}

		public void CloseOverlay()
		{
			if (_overlay is null)
				return;

			PQ.Desktop.Widgets.Remove(_overlay);
			_overlay = null;
			ClearEnemyHover();
			RecruitPendingCompanion();
			UpdateStatusLabel();
		}

		public void RestAtInn(string innName)
		{
			CloseOverlay();
			ShowMessage($"You rest at {innName}'s inn. The party wakes fully refreshed.");
			PQ.LogInfo("Rested at inn '{0}' on map '{1}'", innName, _map.Id);
		}

		public void ReceiveBlessing(string templeName)
		{
			CloseOverlay();
			ShowMessage($"You receive the blessing of {templeName}. You feel refreshed and protected.");
			PQ.LogInfo("Received blessing at '{0}' on map '{1}'", templeName, _map.Id);
		}

		private void ShowMessage(string message)
		{
			_message = message;
			_messageTimeRemaining = 4f;
		}

		private void UpdateEnemyTooltip()
		{
			if (_map is null)
			{
				ClearEnemyHover();
				return;
			}

			var mouse = Mouse.GetState();
			if (mouse.X < 0 || mouse.Y < 0 || mouse.X >= PQ.GraphicsDevice.Viewport.Width || mouse.Y >= PQ.GraphicsDevice.Viewport.Height)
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
			PQ.Desktop.ShowTooltip(_enemyTooltipAnchor, new Point(mouse.X + 18, mouse.Y + 18));
		}

		private void ClearEnemyHover()
		{
			if (_hoveredEnemy is null)
				return;

			_hoveredEnemy = null;
			PQ.Desktop.HideTooltip();
		}

		private static float GetCameraZoom(MapKind kind)
		{
			return kind == MapKind.Overworld ? 1.7f : 2.8f;
		}

		private int GetPartySkillBonus(Skill skill)
		{
			var party = PQ.Party;
			if (party.Members.Count == 0)
				return 0;

			var best = int.MinValue;
			foreach (var member in party.Members)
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
			var player = PQ.PlayerCharacter;
			var locationTitle = _map.Kind == MapKind.Overworld
				? $"{_title} — {player.Name} | Overworld — {_map.Name}"
				: $"{_title} — {player.Name} ({_map.Name})";
			var party = PQ.Party;
			var partyText = $" | Party {party.Members.Count}/{party.MaxSize} | P: Party | J: Journal | F5: Save";
			var locationHint = mapLocation is null
				? GetFacingInteractionHint()
				: FormatInteractionHint($"Enter {mapLocation.Label}");
			_statusLabel.Text = exit is null
				? $"{locationTitle}{partyText}{locationHint}"
				: $"{locationTitle}{partyText}{locationHint} | {exit.Label} → {exit.TargetMap.Id}";
		}

		private string GetFacingInteractionHint()
		{
			var (dx, dy) = FacingDelta(_heroMovement.Animation.Facing);
			var facingX = _heroMovement.TileX + dx;
			var facingY = _heroMovement.TileY + dy;

			var npc = _map.GetNpcAt(facingX, facingY);
			if (npc is not null)
				return $" | Walk into {npc.Name} to {GetNpcActionVerb(npc)}";

			var poi = _map.GetPointOfInterestAt(facingX, facingY);
			if (poi is not null)
				return FormatInteractionHint($"Inspect {poi.Name}");

			return string.Empty;
		}

		private static string GetNpcActionVerb(MapNpc npc)
		{
			if (!string.IsNullOrWhiteSpace(npc.CompanionId))
				return PQ.Party is not null && PQ.Party.HasCompanion(npc.CompanionId) ? "talk" : "recruit";

			return npc.Service switch
			{
				NpcService.Inn => "rest",
				NpcService.Shop => "shop",
				NpcService.Temple => "receive a blessing",
				_ => "talk"
			};
		}

		public SaveData BuildSaveData()
		{
			var equipment = new List<EquipmentEntry>();
			var party = PQ.Party;
			if (party is not null)
			{
				for (var i = 0; i < party.Members.Count; i++)
				{
					var ownerId = i == 0
						? SaveData.HeroOwnerId
						: i - 1 < party.CompanionIds.Count ? party.CompanionIds[i - 1] : string.Empty;
					if (string.IsNullOrWhiteSpace(ownerId))
						continue;

					foreach (var pair in party.Members[i].Equipment)
						equipment.Add(new EquipmentEntry(ownerId, pair.Key, pair.Value));
				}
			}

			var quests = new List<QuestEntry>();
			if (PQ.QuestLog is not null)
			{
				foreach (var quest in PQ.QuestLog.ActiveQuests)
					quests.Add(new QuestEntry(quest, PQ.QuestLog.GetCompletedObjectiveCount(quest), false));
				foreach (var quest in PQ.QuestLog.CompletedQuests)
					quests.Add(new QuestEntry(quest, quest.Objectives.Length, true));
			}

			var items = PQ.Inventory is null
				? Array.Empty<ItemEntry>()
				: PQ.Inventory.Items.Select(entry => new ItemEntry(entry.Item, entry.Count)).ToArray();

			var companionProgress = new List<CompanionProgressEntry>();
			if (party is not null)
			{
				for (var i = 1; i < party.Members.Count; i++)
				{
					var ownerId = i - 1 < party.CompanionIds.Count ? party.CompanionIds[i - 1] : string.Empty;
					if (string.IsNullOrWhiteSpace(ownerId))
						continue;
					var member = party.Members[i];
					companionProgress.Add(new CompanionProgressEntry(
						ownerId,
						member.Level,
						member.ExperiencePoints,
						member.PendingFeatChoices,
						member.PendingAbilityChoices,
						member.Feats
							.Where(feat => !string.Equals(feat.Id, member.Background.SkillFeatId, StringComparison.Ordinal))
							.ToArray(),
						member.SelectedAbilities.ToArray()));
				}
			}

			return new SaveData
			{
				Character = PQ.PlayerCharacter,
				Companions = party?.CompanionIds.ToArray() ?? Array.Empty<string>(),
				Gold = PQ.Inventory?.Gold ?? 0,
				Items = items,
				MapId = _map.Id,
				TileX = _heroMovement.TileX,
				TileY = _heroMovement.TileY,
				Facing = _heroMovement.Animation.Facing,
				OpenedLootPoints = _openedLootPoints.OrderBy(point => point, StringComparer.Ordinal).ToArray(),
				StoryFlags = PQ.StoryState?.Flags.OrderBy(flag => flag, StringComparer.Ordinal).ToArray() ?? Array.Empty<string>(),
				PlayedScenes = PQ.StoryState?.PlayedScenes.OrderBy(scene => scene, StringComparer.Ordinal).ToArray() ?? Array.Empty<string>(),
				TriggeredTriggers = PQ.StoryState?.TriggeredTriggers.OrderBy(trigger => trigger, StringComparer.Ordinal).ToArray() ?? Array.Empty<string>(),
				Equipment = equipment.ToArray(),
				Quests = quests.ToArray(),
				CompanionProgress = companionProgress.ToArray()
			};
		}

		private static bool IsWalkable(GameMap map, int x, int y)
		{
			return x >= 0 && y >= 0 && x < map.Width && y < map.Height && !map.IsSolid(x, y);
		}

		private static (int X, int Y) FindFirstWalkableTile(GameMap map)
		{
			for (var y = 0; y < map.Height; y++)
			{
				for (var x = 0; x < map.Width; x++)
				{
					if (!map.IsSolid(x, y))
						return (x, y);
				}
			}

			throw new InvalidOperationException($"Map '{map.Id}' has no walkable tiles.");
		}

		private static string FormatInteractionHint(string action)
		{
			return $" | Press /c[#FFD700]E/c[#F0EAD6]: {action}";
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
	}
}
