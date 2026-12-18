using System;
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

		private readonly EncounterDefinition _encounter;
		private readonly CombatEngine _engine;
		private readonly GameView _returnTo;
		private readonly InitiativeRibbon _ribbon;
		private readonly CombatLog _log;
		private readonly CombatBattlefield _battlefield;
		private readonly CombatActionMenu _actionMenu;
		private UiActionMode _mode;
		private CombatAbilityDefinition _pendingAbility;
		private ItemDefinition _pendingConsumable;
		private string _targetPrompt = string.Empty;
		private bool _outcomeLogged;
		private KeyboardState _previousKeyboardState;

		internal CombatEngine Engine => _engine;
		internal bool IsTargeting => _mode != UiActionMode.None;

		public CombatScreen(EncounterDefinition encounter, string introMessage, CombatEngine engine, GameView returnTo)
		{
			ArgumentNullException.ThrowIfNull(encounter);
			ArgumentNullException.ThrowIfNull(engine);
			ArgumentNullException.ThrowIfNull(returnTo);
			_encounter = encounter;
			_engine = engine;
			_returnTo = returnTo;
			BuildUI();

			HorizontalAlignment = HorizontalAlignment.Stretch;
			VerticalAlignment = VerticalAlignment.Stretch;
			_labelHeader.Top = 14;
			_buttonContinue.Click += (_, _) => _returnTo.ResumeAfterCombat();

			_ribbon = new InitiativeRibbon(_engine);
			_log = new CombatLog { Left = InitiativeRibbon.RibbonWidth + 10 };
			_battlefield = new CombatBattlefield(this);
			_actionMenu = new CombatActionMenu(this);
			Widgets.Insert(0, _battlefield);
			Widgets.Insert(1, _ribbon);
			Widgets.Insert(2, _log);
			Widgets.Insert(3, _actionMenu);

			AddLog($"Battle begins: {_encounter.Name}.");
			if (!string.IsNullOrWhiteSpace(introMessage))
				AddLog(introMessage);
			AdvanceEnemyTurns();
			Refresh();
		}

		public override void InternalRender(RenderContext context)
		{
			PollKeyboard();
			base.InternalRender(context);
		}

		private void PollKeyboard()
		{
			var keyboard = Keyboard.GetState();
			if (_actionMenu.Visible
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

			if (!_engine.IsOver && active is not null && active.Team == CombatTeam.Party)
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
			if (_engine.IsOver || _mode == UiActionMode.None || !IsValidTargetForCurrentMode(target))
				return;

			var active = _engine.ActiveCombatant;
			if (active is null || active.Team != CombatTeam.Party)
				return;

			switch (_mode)
			{
				case UiActionMode.Attack:
				{
					var result = _engine.TryStrike(target);
					if (result is null)
						return;
					_log.AddStrikeResult(result);
					AfterPlayerAction();
					return;
				}
				case UiActionMode.Ability:
				{
					if (_pendingAbility is null)
						return;
					var result = _engine.TryUseAbility(target, _pendingAbility);
					if (result is null)
						return;
					_log.AddAbilityResult(result);
					AfterPlayerAction();
					return;
				}
				case UiActionMode.Consumable:
				{
					if (_pendingConsumable is null || PQ.Inventory is null)
						return;
					var result = _engine.TryUseConsumable(target, _pendingConsumable, PQ.Inventory);
					if (result is null)
						return;
					_log.AddAbilityResult(result);
					AfterPlayerAction();
					return;
				}
			}
		}

		internal bool IsValidTargetForCurrentMode(Combatant target)
		{
			if (_engine.IsOver || target is null || !target.IsAlive)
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
			BeginTargeting(UiActionMode.Attack, null, null, "enemy");
		}

		internal void OnAbilitySelected(CombatAbilityDefinition ability)
		{
			ArgumentNullException.ThrowIfNull(ability);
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
			BeginTargeting(UiActionMode.Consumable, null, item, item.Name);
		}

		internal void CancelTargeting()
		{
			ResetSelection();
			Refresh();
		}

		internal void EndPlayerTurn()
		{
			if (_engine.IsOver)
				return;

			var active = _engine.ActiveCombatant;
			if (active is null)
				return;

			AddLog($"{active.Name} ends their turn.");
			_engine.EndTurn();
			ResetSelection();
			AdvanceEnemyTurns();
			Refresh();
		}

		private void AdvanceEnemyTurns()
		{
			while (!_engine.IsOver
				&& _engine.ActiveCombatant is not null
				&& _engine.ActiveCombatant.Team == CombatTeam.Enemies)
			{
				var enemy = _engine.ActiveCombatant;
				AddLog($"{enemy.Name}'s turn.");
				var acted = _engine.RunAiTurn(_log.AddAiAction);
				if (!acted)
					AddLog($"{enemy.Name} has no action to take.");
				if (!_engine.IsOver)
					_engine.EndTurn();
			}

			if (_engine.IsOver)
				LogOutcomeIfNeeded();
			else if (_engine.ActiveCombatant is not null)
				AddLog($"Round {_engine.Round} — {_engine.ActiveCombatant.Name}'s turn.");
		}

		private void ExecuteAbilityDirectly(Combatant target, CombatAbilityDefinition ability)
		{
			var result = _engine.TryUseAbility(target, ability);
			if (result is null)
				return;

			_log.AddAbilityResult(result);
			AfterPlayerAction();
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
				_labelHeader.Text = $"{_encounter.Name} — {(_engine.Outcome == CombatOutcome.Victory ? "Victory" : "Defeat")}";
				return;
			}

			if (active is null)
			{
				_labelHeader.Text = _encounter.Name;
				return;
			}

			_labelHeader.Text = $"{_encounter.Name} — Round {_engine.Round} — {active.Name} ({_engine.ActionsRemaining}/3 actions)";
		}

		private void UpdateResult()
		{
			_panelResult.Visible = _engine.IsOver;
			if (!_engine.IsOver)
				return;

			_labelResult.Text = _engine.Outcome == CombatOutcome.Victory
				? "Victory! The enemies are defeated."
				: "Defeat... The party has fallen.";
			_buttonContinue.Content = new Label
			{
				Text = _engine.Outcome == CombatOutcome.Victory ? "Victory — Continue" : "Defeat — Continue"
			};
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
			_log.AddLine(_engine.Outcome == CombatOutcome.Victory
				? "Victory! The enemies are defeated."
				: "Defeat... The party has fallen.");
		}
	}
}
