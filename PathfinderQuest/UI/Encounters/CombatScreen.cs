using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class CombatScreen
	{
		private enum UiActionMode
		{
			None,
			Attack,
			Ability,
			Consumable
		}

		private enum FlowPhase
		{
			None,
			PlayerAction,
			EnemyStart,
			EnemyAction
		}

		private const float PlayerActionSeconds = 0.8f;
		private const float EnemyActionSeconds = 0.85f;
		private const float EnemyTurnStartSeconds = 0.45f;

		private readonly EncounterDefinition _encounter;
		private readonly CombatEngine _engine;
		private readonly GameView _returnTo;
		private readonly bool _awardRewards;
		private readonly InitiativeRibbon _ribbon;
		private readonly CombatLog _log;
		private readonly CombatBattlefield _battlefield;
		private readonly CombatActionMenu _actionMenu;
		private readonly Stopwatch _flowStopwatch = new();
		private UiActionMode _mode;
		private CombatAbilityDefinition _pendingAbility;
		private ItemDefinition _pendingConsumable;
		private string _targetPrompt = string.Empty;
		private bool _outcomeLogged;
		private bool _rewardsProcessed;
		private KeyboardState _previousKeyboardState;
		private FlowPhase _phase;
		private float _phaseTimer;
		private TimeSpan _lastFlowTime;

		internal CombatEngine Engine => _engine;
		internal bool IsTargeting => _mode != UiActionMode.None;

		public CombatScreen(EncounterDefinition encounter, string introMessage, CombatEngine engine, GameView returnTo, bool awardRewards = true)
		{
			ArgumentNullException.ThrowIfNull(encounter);
			ArgumentNullException.ThrowIfNull(engine);
			ArgumentNullException.ThrowIfNull(returnTo);
			_encounter = encounter;
			_engine = engine;
			_returnTo = returnTo;
			_awardRewards = awardRewards;
			BuildUI();

			HorizontalAlignment = HorizontalAlignment.Stretch;
			VerticalAlignment = VerticalAlignment.Stretch;
			_labelHeader.Top = 14;
			_buttonContinue.Click += (_, _) => FinishCombat();
			_buttonLoadSave.Click += (_, _) => LoadLastSaveAfterDefeat();
			_buttonMainMenu.Click += (_, _) => PQ.ShowScreen(new MainMenu());

			_ribbon = new InitiativeRibbon(_engine);
			_log = new CombatLog { Left = InitiativeRibbon.RibbonWidth + 10 };
			_battlefield = new CombatBattlefield(this);
			_actionMenu = new CombatActionMenu(this);
			Widgets.Insert(0, _battlefield);
			Widgets.Insert(1, _ribbon);
			Widgets.Insert(2, _log);
			Widgets.Insert(3, _actionMenu);

			_flowStopwatch.Start();
			_lastFlowTime = _flowStopwatch.Elapsed;

			AddLog($"Battle begins: {_encounter.Name}.");
			if (!string.IsNullOrWhiteSpace(introMessage))
				AddLog(introMessage);
			Refresh();
			if (_engine.IsOver)
				LogOutcomeIfNeeded();
			else if (_engine.ActiveCombatant is not null && _engine.ActiveCombatant.Team == CombatTeam.Enemies)
				StartEnemyTurn();
			else
				LogTurnStart();
		}

		public override void InternalRender(RenderContext context)
		{
			var now = _flowStopwatch.Elapsed;
			var deltaSeconds = (float)(now - _lastFlowTime).TotalSeconds;
			_lastFlowTime = now;
			if (deltaSeconds < 0f)
				deltaSeconds = 0f;
			if (deltaSeconds > 0.1f)
				deltaSeconds = 0.1f;

			UpdateFlow(deltaSeconds);
			PollKeyboard();
			base.InternalRender(context);
		}

		private void UpdateFlow(float deltaSeconds)
		{
			if (_phase == FlowPhase.None)
				return;

			_phaseTimer -= deltaSeconds;
			if (_phaseTimer > 0f)
				return;

			var completed = _phase;
			_phase = FlowPhase.None;
			switch (completed)
			{
				case FlowPhase.PlayerAction:
					AfterPlayerAction();
					break;
				case FlowPhase.EnemyStart:
					ExecuteEnemyAction();
					break;
				case FlowPhase.EnemyAction:
					CompleteEnemyAction();
					break;
			}
		}

		private void PollKeyboard()
		{
			var keyboard = Keyboard.GetState();
			if (_phase == FlowPhase.None
				&& _actionMenu.Visible
				&& !_engine.IsOver
				&& _engine.ActiveCombatant is not null
				&& _engine.ActiveCombatant.Team == CombatTeam.Party)
			{
				foreach (var key in keyboard.GetPressedKeys())
				{
					if (_previousKeyboardState.IsKeyDown(key))
						continue;
					if (!_actionMenu.HandleKeyPressed(key))
						continue;
					if (!_actionMenu.Visible)
						break;
				}
			}

			_previousKeyboardState = keyboard;
		}

		internal void Refresh()
		{
			if (_engine.IsOver)
				LogOutcomeIfNeeded();

			var active = _engine.ActiveCombatant;
			_ribbon.Sync(active);
			_battlefield.Rebuild();

			if (_phase == FlowPhase.None && !_engine.IsOver && active is not null && active.Team == CombatTeam.Party)
			{
				_actionMenu.Rebuild(active, _mode != UiActionMode.None, _targetPrompt);
				_actionMenu.Show();
			}
			else
			{
				_actionMenu.Hide();
			}

			UpdateHeader();
			UpdateResult();
		}

		internal void OnUnitClicked(Combatant target)
		{
			if (_phase != FlowPhase.None || _engine.IsOver || _mode == UiActionMode.None || !IsValidTargetForCurrentMode(target))
				return;

			var active = _engine.ActiveCombatant;
			if (active is null || active.Team != CombatTeam.Party)
				return;

			switch (_mode)
			{
				case UiActionMode.Attack:
				{
					var result = _engine.TryStrike(target);
					if (result is not null)
						PresentStrike(result, FlowPhase.PlayerAction);
					return;
				}
				case UiActionMode.Ability:
				{
					if (_pendingAbility is null)
						return;
					var result = _engine.TryUseAbility(target, _pendingAbility);
					if (result is not null)
						PresentAbility(result, FlowPhase.PlayerAction);
					return;
				}
				case UiActionMode.Consumable:
				{
					if (_pendingConsumable is null || PQ.Inventory is null)
						return;
					var result = _engine.TryUseConsumable(target, _pendingConsumable, PQ.Inventory);
					if (result is not null)
						PresentAbility(result, FlowPhase.PlayerAction);
					return;
				}
			}
		}

		internal bool IsValidTargetForCurrentMode(Combatant target)
		{
			if (_phase != FlowPhase.None || _engine.IsOver || target is null || !target.IsAlive)
				return false;
			var active = _engine.ActiveCombatant;
			if (active is null || active.Team != CombatTeam.Party)
				return false;

			switch (_mode)
			{
				case UiActionMode.Attack:
					return _engine.ActionsRemaining >= 1
						&& active.Attacks.Count > 0
						&& target.Team != active.Team;
				case UiActionMode.Ability:
					return _pendingAbility is not null
						&& _engine.ActionsRemaining >= _pendingAbility.ActionCost
						&& IsValidAbilityTarget(active, _pendingAbility.Target, target);
				case UiActionMode.Consumable:
					return _pendingConsumable?.Ability is not null
						&& _engine.ActionsRemaining >= _pendingConsumable.Ability.ActionCost
						&& IsValidAbilityTarget(active, _pendingConsumable.Ability.Target, target);
				default:
					return false;
			}
		}

		internal void BeginAttackTargeting()
		{
			if (_phase != FlowPhase.None)
				return;
			BeginTargeting(UiActionMode.Attack, null, null, "enemy");
		}

		internal void OnAbilitySelected(CombatAbilityDefinition ability)
		{
			ArgumentNullException.ThrowIfNull(ability);
			if (_phase != FlowPhase.None)
				return;
			var active = _engine.ActiveCombatant;
			if (active is null)
				return;

			if (ability.Target == CombatAbilityTarget.Self)
				ExecuteAbilityDirectly(active, ability);
			else
				BeginTargeting(UiActionMode.Ability, ability, null, ability.Name);
		}

		internal void OnItemSelected(ItemDefinition item)
		{
			ArgumentNullException.ThrowIfNull(item);
			if (_phase != FlowPhase.None)
				return;
			BeginTargeting(UiActionMode.Consumable, null, item, item.Name);
		}

		internal void RetreatFromCombat()
		{
			if (_phase != FlowPhase.None || _engine.IsOver)
				return;

			ResetSelection();
			_actionMenu.Hide();
			if (!_engine.Retreat())
				return;
			LogOutcomeIfNeeded();
			Refresh();
		}

		internal void CancelTargeting()
		{
			if (_phase != FlowPhase.None)
				return;
			ResetSelection();
			Refresh();
		}

		internal void EndPlayerTurn()
		{
			if (_phase != FlowPhase.None || _engine.IsOver)
				return;
			var active = _engine.ActiveCombatant;
			if (active is null)
				return;

			AddLog($"{active.Name} ends their turn.");
			_engine.EndTurn();
			ResetSelection();
			_actionMenu.Hide();
			Refresh();
			if (_engine.IsOver)
			{
				LogOutcomeIfNeeded();
				UpdateResult();
				return;
			}

			var next = _engine.ActiveCombatant;
			if (next is not null && next.Team == CombatTeam.Enemies)
				StartEnemyTurn();
			else if (next is not null)
				LogTurnStart();
		}

		private void ExecuteEnemyAction()
		{
			if (_engine.IsOver)
			{
				LogOutcomeIfNeeded();
				Refresh();
				return;
			}

			var enemy = _engine.ActiveCombatant;
			if (enemy is null || enemy.Team != CombatTeam.Enemies)
				return;

			var action = EnemyAi.TryTakeAction(_engine);
			if (action is null)
			{
				AddLog($"{enemy.Name} has no useful action.");
				EndEnemyTurn();
				return;
			}

			switch (action.Kind)
			{
				case EnemyAiActionKind.Strike:
					PresentStrike(action.Strike, FlowPhase.EnemyAction);
					break;
				case EnemyAiActionKind.Ability:
					PresentAbility(action.Ability, FlowPhase.EnemyAction);
					break;
				default:
					_log.AddAiAction(action);
					BeginPhase(FlowPhase.EnemyAction, EnemyActionSeconds);
					break;
			}
		}

		private void CompleteEnemyAction()
		{
			if (_engine.IsOver)
			{
				LogOutcomeIfNeeded();
				Refresh();
				return;
			}

			Refresh();
			var active = _engine.ActiveCombatant;
			if (active is not null && active.Team == CombatTeam.Enemies)
				ExecuteEnemyAction();
		}

		private void EndEnemyTurn()
		{
			if (_engine.IsOver)
			{
				LogOutcomeIfNeeded();
				Refresh();
				return;
			}

			var enemy = _engine.ActiveCombatant;
			if (enemy is not null)
				_engine.EndTurn();
			ResetSelection();
			Refresh();
			if (_engine.IsOver)
			{
				LogOutcomeIfNeeded();
				UpdateResult();
				return;
			}

			var next = _engine.ActiveCombatant;
			if (next is null)
				return;
			if (next.Team == CombatTeam.Enemies)
				StartEnemyTurn();
			else
				LogTurnStart();
		}

		private void StartEnemyTurn()
		{
			if (_engine.IsOver)
				return;
			var enemy = _engine.ActiveCombatant;
			if (enemy is null || enemy.Team != CombatTeam.Enemies)
				return;

			LogTurnStart();
			_actionMenu.Hide();
			_phase = FlowPhase.EnemyStart;
			_phaseTimer = EnemyTurnStartSeconds;
		}

		private void PresentStrike(CombatStrikeResult result, FlowPhase nextPhase)
		{
			_log.AddStrikeResult(result);
			_battlefield.FindUnit(result.Attacker)?.PlayAttack();
			_battlefield.FindUnit(result.Target)?.PlayHit(0.1f);
			if (result.Damage > 0)
			{
				var color = result.Check.Degree == CombatDegreeOfSuccess.CriticalSuccess ? Color.Gold : Color.OrangeRed;
				_battlefield.ShowFloatingText(result.Target, $"-{result.Damage}", color);
			}
			else
			{
				var text = result.Check.Degree == CombatDegreeOfSuccess.CriticalFailure ? "Critical Miss" : "Miss";
				_battlefield.ShowFloatingText(result.Target, text, Color.LightGray);
			}

			BeginPhase(nextPhase, nextPhase == FlowPhase.EnemyAction ? EnemyActionSeconds : PlayerActionSeconds);
		}

		private void PresentAbility(CombatAbilityResult result, FlowPhase nextPhase)
		{
			_log.AddAbilityResult(result);
			_battlefield.FindUnit(result.Caster)?.PlayCast();
			var targetWidget = _battlefield.FindUnit(result.Target);
			if (!string.IsNullOrWhiteSpace(result.Ability.HealDice))
			{
				targetWidget?.PlayHeal();
				_battlefield.ShowFloatingText(result.Target, $"+{result.Healing}", Color.LightGreen);
			}
			else if (result.Damage > 0)
			{
				targetWidget?.PlayHit(0.1f);
				_battlefield.ShowFloatingText(result.Target, $"-{result.Damage}", Color.OrangeRed);
			}
			else if (result.AppliedConditions.Length > 0)
			{
				targetWidget?.PlayHit(0.1f);
				_battlefield.ShowFloatingText(result.Target, result.AppliedConditions[0].ToString(), Color.Gold);
			}
			else if (result.Ability.Resolution == CombatAbilityResolution.Save)
			{
				targetWidget?.PlayHit(0.08f);
				_battlefield.ShowFloatingText(result.Target, "Resisted", Color.LightGray);
			}
			else
			{
				targetWidget?.PlayHit(0.1f);
				var text = result.Check?.Degree == CombatDegreeOfSuccess.CriticalFailure ? "Critical Miss" : "Miss";
				_battlefield.ShowFloatingText(result.Target, text, Color.LightGray);
			}

			BeginPhase(nextPhase, nextPhase == FlowPhase.EnemyAction ? EnemyActionSeconds : PlayerActionSeconds);
		}

		private void BeginPhase(FlowPhase phase, float durationSeconds)
		{
			_phase = phase;
			_phaseTimer = durationSeconds;
			_actionMenu.Hide();
			UpdateHeader();
		}

		private void ExecuteAbilityDirectly(Combatant target, CombatAbilityDefinition ability)
		{
			var result = _engine.TryUseAbility(target, ability);
			if (result is null)
				return;

			PresentAbility(result, FlowPhase.PlayerAction);
		}

		private void AfterPlayerAction()
		{
			ResetSelection();
			if (_engine.IsOver)
			{
				LogOutcomeIfNeeded();
				Refresh();
				return;
			}

			if (_engine.ActionsRemaining == 0)
			{
				EndPlayerTurn();
				return;
			}

			Refresh();
		}

		private void BeginTargeting(UiActionMode mode, CombatAbilityDefinition ability, ItemDefinition consumable, string prompt)
		{
			_mode = mode;
			_pendingAbility = ability;
			_pendingConsumable = consumable;
			_targetPrompt = prompt;
			Refresh();
		}

		private void ResetSelection()
		{
			_mode = UiActionMode.None;
			_pendingAbility = null;
			_pendingConsumable = null;
			_targetPrompt = string.Empty;
			_actionMenu.Reset();
		}

		private void LogTurnStart()
		{
			if (_engine.IsOver || _engine.ActiveCombatant is null)
				return;
			_log.AddLine($"Round {_engine.Round} — {_engine.ActiveCombatant.Name}'s turn.");
		}

		private static bool IsValidAbilityTarget(Combatant caster, CombatAbilityTarget targetType, Combatant target)
		{
			return targetType switch
			{
				CombatAbilityTarget.Self => ReferenceEquals(caster, target),
				CombatAbilityTarget.Ally => target.Team == caster.Team,
				CombatAbilityTarget.Enemy => target.Team != caster.Team,
				_ => false
			};
		}

		private void UpdateHeader()
		{
			var active = _engine.ActiveCombatant;
			if (_engine.IsOver)
			{
				_labelHeader.Text = $"{_encounter.Name} — {_engine.Outcome switch
				{
					CombatOutcome.Victory => "Victory",
					CombatOutcome.Retreated => "Retreated",
					_ => "Defeat"
				}}";
				return;
			}

			if (active is null)
			{
				_labelHeader.Text = _encounter.Name;
				return;
			}

			_labelHeader.Text = $"{_encounter.Name} — Round {_engine.Round} — {active.Name}";
		}

		private void UpdateResult()
		{
			_panelResult.Visible = _engine.IsOver;
			if (!_engine.IsOver)
				return;

			var defeat = _engine.Outcome == CombatOutcome.Defeat;
			_buttonContinue.Visible = !defeat;
			_buttonLoadSave.Visible = defeat;
			_buttonMainMenu.Visible = defeat;

			if (_engine.Outcome == CombatOutcome.Victory)
			{
				var summary = new List<string>();
				if (_awardRewards)
				{
					if (_encounter.Experience > 0)
						summary.Add($"+{_encounter.Experience} XP");
					if (_encounter.Gold > 0)
						summary.Add($"+{_encounter.Gold} sp");
					if (_encounter.RewardItems.Length > 0)
						summary.Add(string.Join(", ", _encounter.RewardItems.Select(item => item.Name)));
				}

				_labelResult.Text = summary.Count == 0
					? "Victory! The enemies are defeated."
					: $"Victory! The enemies are defeated.\nRewards: {string.Join(", ", summary)}.";
				_buttonContinue.Content = new Label { Text = "Victory — Continue" };
			}
			else if (_engine.Outcome == CombatOutcome.Retreated)
			{
				_labelResult.Text = "Retreat... The party withdraws safely.";
				_buttonContinue.Content = new Label { Text = "Retreated — Continue" };
			}
			else
			{
				_labelResult.Text = "Defeat... The party has fallen.";
			}
		}

		private void AddLog(string line)
		{
			_log.AddLine(line);
		}

		private void LogOutcomeIfNeeded()
		{
			if (_outcomeLogged || !_engine.IsOver)
				return;
			_outcomeLogged = true;
			_log.AddLine(_engine.Outcome switch
			{
				CombatOutcome.Victory => "Victory! The enemies are defeated.",
				CombatOutcome.Retreated => "The party retreats from battle.",
				_ => "Defeat... The party has fallen."
			});
			AwardVictoryRewardsIfNeeded();
		}

		private void AwardVictoryRewardsIfNeeded()
		{
			if (!_awardRewards || _rewardsProcessed || _engine.Outcome != CombatOutcome.Victory)
				return;

			_rewardsProcessed = true;
			if (PQ.Inventory is not null)
			{
				if (_encounter.Gold > 0)
				{
					PQ.Inventory.AddGold(_encounter.Gold);
					_log.AddLine($"The party finds {_encounter.Gold} silver.");
				}

				foreach (var item in _encounter.RewardItems)
					PQ.Inventory.AddItem(item);
				if (_encounter.RewardItems.Length > 0)
					_log.AddLine($"The party finds: {string.Join(", ", _encounter.RewardItems.Select(item => item.Name))}.");
			}

			var experience = _encounter.Experience;
			if (experience <= 0)
				return;

			_log.AddLine($"The party gains {experience} XP.");
			foreach (var member in PQ.Party.Members)
			{
				var result = ProgressionRules.AwardExperience(member, PQ.Data.Progression, experience);
				if (result.NewLevel <= result.OldLevel)
					continue;

				_log.AddLine($"{member.Name} reaches level {result.NewLevel}!");
				if (member.PendingFeatChoices > 0 || member.PendingAbilityChoices > 0)
					_log.AddLine($"{member.Name} can choose new feats and abilities.");
			}
		}

		private void FinishCombat()
		{
			if (_awardRewards && _engine.Outcome == CombatOutcome.Victory)
				PQ.SaveGameState();
			_returnTo.ResumeAfterCombat();
		}

		private void LoadLastSaveAfterDefeat()
		{
			var saveName = PQ.CurrentSaveName;
			if (string.IsNullOrWhiteSpace(saveName) || PQ.Saves is null || !PQ.Saves.Exists(saveName))
			{
				PQ.ShowScreen(new MainMenu());
				return;
			}

			PQ.PlaySave(saveName);
		}
	}
}
