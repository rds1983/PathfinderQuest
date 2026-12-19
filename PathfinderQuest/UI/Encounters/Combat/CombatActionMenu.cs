using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	internal sealed class CombatActionMenu : HorizontalStackPanel
	{
		private enum MenuPage
		{
			Root,
			Abilities,
			Spells,
			Items
		}

		private enum RowCommand
		{
			Attack,
			AbilitiesPage,
			SpellsPage,
			ItemsPage,
			EndTurn,
			Retreat,
			Back,
			Cancel,
			Ability,
			Item
		}

		private sealed class Shortcut
		{
			public Keys Key { get; init; }
			public RowCommand Command { get; init; }
			public CombatAbilityDefinition Ability { get; init; }
			public ItemDefinition Item { get; init; }
		}

		private readonly CombatScreen _screen;
		private readonly CombatEngine _engine;
		private readonly CombatActionPointsWidget _actionPoints;
		private readonly List<Shortcut> _shortcuts = new();
		private MenuPage _page;

		public CombatActionMenu(CombatScreen screen)
		{
			_screen = screen ?? throw new ArgumentNullException(nameof(screen));
			_engine = screen.Engine;
			_actionPoints = new CombatActionPointsWidget(_engine);

			Background = new SolidBrush("#1B2030");
			Border = new SolidBrush("#3C435A");
			BorderThickness = new Thickness(1);
			Padding = new Thickness(6, 2);
			Spacing = 6;
			HorizontalAlignment = HorizontalAlignment.Center;
			VerticalAlignment = VerticalAlignment.Center;
			Left = InitiativeRibbon.RibbonWidth / 2;
			Visible = false;
		}

		public void Reset()
		{
			_page = MenuPage.Root;
		}

		public void Hide()
		{
			Visible = false;
			_shortcuts.Clear();
		}

		public void Show()
		{
			Visible = true;
		}

		public bool HandleKeyPressed(Keys key)
		{
			if (!Visible)
				return false;

			if (key == Keys.Escape)
			{
				if (_screen.IsTargeting)
				{
					_screen.CancelTargeting();
					return true;
				}

				if (_page != MenuPage.Root)
				{
					SetPage(MenuPage.Root);
					return true;
				}

				return false;
			}

			foreach (var shortcut in _shortcuts)
			{
				if (shortcut.Key == key)
				{
					HandleRowCommand(shortcut.Command, shortcut.Ability, shortcut.Item);
					return true;
				}
			}

			return false;
		}

		public void Rebuild(Combatant active, bool targeting, string targetPrompt)
		{
			Widgets.Clear();
			_shortcuts.Clear();
			if (targeting)
			{
				Widgets.Add(CreateTitle($"Target: {targetPrompt}"));
				AddCommand("Cancel", 0, true, RowCommand.Cancel, Keys.C);
			}
			else
			{
				switch (_page)
				{
					case MenuPage.Root:
						AddRootMenu(active);
						break;
					case MenuPage.Abilities:
						AddAbilityMenu(active, CombatAbilityKind.Ability, "Ability");
						break;
					case MenuPage.Spells:
						AddAbilityMenu(active, CombatAbilityKind.Spell, "Spell");
						break;
					case MenuPage.Items:
						AddItemMenu();
						break;
				}
			}

			_actionPoints.Refresh();
			Widgets.Add(_actionPoints);
		}

		private void AddRootMenu(Combatant active)
		{
			var actionsRemaining = _engine.ActionsRemaining;
			AddCommand(
				"Attack",
				0,
				actionsRemaining >= 1 && active.Attacks.Count > 0,
				RowCommand.Attack,
				Keys.A);
			AddCommand(
				"Ability",
				1,
				active.Abilities.Any(ability => ability.Kind == CombatAbilityKind.Ability),
				RowCommand.AbilitiesPage,
				Keys.B);
			AddCommand(
				"Spell",
				0,
				active.Abilities.Any(ability => ability.Kind == CombatAbilityKind.Spell),
				RowCommand.SpellsPage,
				Keys.S);
			AddCommand(
				"Item",
				0,
				HasConsumables(),
				RowCommand.ItemsPage,
				Keys.I);
			AddCommand("End Turn", 0, true, RowCommand.EndTurn, Keys.E);
			AddCommand("Retreat", 0, true, RowCommand.Retreat, Keys.R);
		}

		private void AddAbilityMenu(Combatant active, CombatAbilityKind kind, string title)
		{
			Widgets.Add(CreateTitle(title));
			var usedKeys = new HashSet<Keys> { Keys.B, Keys.C };
			foreach (var ability in active.Abilities.Where(candidate => candidate.Kind == kind))
			{
				var enabled = _engine.ActionsRemaining >= ability.ActionCost;
				var (highlightIndex, key) = FindShortcut(ability.Name, usedKeys);
				usedKeys.Add(key);
				AddCommand(
					$"{ability.Name} ({ability.ActionCost})",
					highlightIndex,
					enabled,
					RowCommand.Ability,
					key,
					ability: ability,
					tooltip: ability.Description);
			}

			AddCommand("Back", 0, true, RowCommand.Back, Keys.B);
		}

		private void AddItemMenu()
		{
			Widgets.Add(CreateTitle("Item"));
			var usedKeys = new HashSet<Keys> { Keys.B, Keys.C };
			if (PQ.Inventory is not null)
			{
				foreach (var entry in PQ.Inventory.Items.Where(candidate => candidate.Item.Kind == ItemKind.Consumable && candidate.Item.Ability is not null))
				{
					var enabled = _engine.ActionsRemaining >= entry.Item.Ability.ActionCost;
					var (highlightIndex, key) = FindShortcut(entry.Item.Name, usedKeys);
					usedKeys.Add(key);
					AddCommand(
						$"{entry.Item.Name} ({entry.Count})",
						highlightIndex,
						enabled,
						RowCommand.Item,
						key,
						item: entry.Item,
						tooltip: entry.Item.Description);
				}
			}

			AddCommand("Back", 0, true, RowCommand.Back, Keys.B);
		}

		private void HandleRowCommand(RowCommand command, CombatAbilityDefinition ability, ItemDefinition item)
		{
			switch (command)
			{
				case RowCommand.Attack:
					_screen.BeginAttackTargeting();
					break;
				case RowCommand.AbilitiesPage:
					SetPage(MenuPage.Abilities);
					break;
				case RowCommand.SpellsPage:
					SetPage(MenuPage.Spells);
					break;
				case RowCommand.ItemsPage:
					SetPage(MenuPage.Items);
					break;
				case RowCommand.EndTurn:
					_screen.EndPlayerTurn();
					break;
				case RowCommand.Retreat:
					_screen.RetreatFromCombat();
					break;
				case RowCommand.Back:
					SetPage(MenuPage.Root);
					break;
				case RowCommand.Cancel:
					_screen.CancelTargeting();
					break;
				case RowCommand.Ability:
					_screen.OnAbilitySelected(ability);
					break;
				case RowCommand.Item:
					_screen.OnItemSelected(item);
					break;
			}
		}

		private void SetPage(MenuPage page)
		{
			_page = page;
			_screen.Refresh();
		}

		private bool HasConsumables()
		{
			return PQ.Inventory is not null
				&& PQ.Inventory.Items.Any(entry => entry.Item.Kind == ItemKind.Consumable && entry.Item.Ability is not null);
		}

		private Label CreateTitle(string text)
		{
			return new Label
			{
				Text = text,
				TextColor = Color.Gold,
				Padding = new Thickness(8, 4),
				VerticalAlignment = VerticalAlignment.Center
			};
		}

		private void AddCommand(
			string text,
			int highlightIndex,
			bool enabled,
			RowCommand command,
			Keys key,
			CombatAbilityDefinition ability = null,
			ItemDefinition item = null,
			string tooltip = null)
		{
			var label = new Label
			{
				Text = HighlightKey(text, highlightIndex, enabled),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			var button = new Button
			{
				Content = label,
				Enabled = enabled,
				Tooltip = tooltip
			};
			if (enabled)
			{
				button.Click += (_, _) => HandleRowCommand(command, ability, item);
				_shortcuts.Add(new Shortcut
				{
					Key = key,
					Command = command,
					Ability = ability,
					Item = item
				});
			}
			Widgets.Add(button);
		}

		private static string HighlightKey(string text, int highlightIndex, bool enabled)
		{
			if (highlightIndex < 0 || highlightIndex >= text.Length)
				return text;

			var baseColor = enabled ? "#FFFFFF" : "#808080";
			var before = text[..highlightIndex];
			var character = text[highlightIndex];
			var after = text[(highlightIndex + 1)..];
			return $"/c[{baseColor}]{before}/c[#FFD700]{character}/c[{baseColor}]{after}";
		}

		private static (int Index, Keys Key) FindShortcut(string text, HashSet<Keys> usedKeys)
		{
			for (var i = 0; i < text.Length; i++)
			{
				var character = text[i];
				if (!char.IsLetter(character))
					continue;
				var key = ToKey(char.ToUpperInvariant(character));
				if (!usedKeys.Contains(key))
					return (i, key);
			}

			for (var i = 0; i < text.Length; i++)
			{
				var character = text[i];
				if (char.IsLetter(character))
					return (i, ToKey(char.ToUpperInvariant(character)));
			}

			return (-1, Keys.None);
		}

		private static Keys ToKey(char upperLetter)
		{
			return (Keys)((int)Keys.A + (upperLetter - 'A'));
		}
	}
}
