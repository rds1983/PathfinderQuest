using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;

namespace PathfinderQuest.UI
{
	public partial class SaveSelectScreen
	{
		private readonly List<(string Name, string Summary, Button Button, Label Label)> _saveRows = new();
		private string _selectedSaveName;
		private Panel _deleteConfirmation;

		public SaveSelectScreen()
		{
			BuildUI();

			_buttonLoad.Click += (_, _) =>
			{
				if (!string.IsNullOrWhiteSpace(_selectedSaveName))
					PQ.PlaySave(_selectedSaveName);
			};
			_buttonDelete.Click += (_, _) => AskDeleteSelected();
			_buttonNewGame.Click += (_, _) => PQ.ShowScreen(new CharacterCreationScreen());
			_buttonBack.Click += (_, _) => PQ.ShowScreen(new MainMenu());
			RefreshSaves();
		}

		private void RefreshSaves()
		{
			_panelSaves.Widgets.Clear();
			_saveRows.Clear();
			var names = PQ.Saves.ListSaveNames();
			if (_selectedSaveName is not null && !names.Contains(_selectedSaveName))
				_selectedSaveName = null;

			_labelEmpty.Text = names.Count == 0 ? "No saved games yet." : string.Empty;
			foreach (var name in names)
			{
				var capturedName = name;
				var summary = GetSaveSummary(name);
				var label = new Label { Text = summary };
				var button = new Button
				{
					Width = 1120,
					Content = label
				};
				button.Click += (_, _) => SelectSave(capturedName);
				button.TouchDoubleClick += (_, _) => PQ.PlaySave(capturedName);
				_saveRows.Add((name, summary, button, label));
				_panelSaves.Widgets.Add(button);
			}

			UpdateSelection();
		}

		private void SelectSave(string name)
		{
			_selectedSaveName = name;
			UpdateSelection();
		}

		private void UpdateSelection()
		{
			foreach (var row in _saveRows)
			{
				var selected = string.Equals(row.Name, _selectedSaveName, StringComparison.Ordinal);
				row.Label.Text = $"{(selected ? "> " : "  ")}{row.Summary}";
				row.Label.TextColor = selected ? Color.Gold : Color.White;
			}

			_buttonLoad.Enabled = !string.IsNullOrWhiteSpace(_selectedSaveName);
			_buttonDelete.Enabled = !string.IsNullOrWhiteSpace(_selectedSaveName);
		}

		private void AskDeleteSelected()
		{
			if (string.IsNullOrWhiteSpace(_selectedSaveName) || _deleteConfirmation is not null)
				return;

			var saveName = _selectedSaveName;
			var root = new Panel
			{
				HorizontalAlignment = HorizontalAlignment.Stretch,
				VerticalAlignment = VerticalAlignment.Stretch,
				Background = new SolidBrush("#000000AA")
			};
			var card = new VerticalStackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Width = 760,
				Spacing = 12,
				Padding = new Thickness(24),
				Background = new SolidBrush("#1E2235")
			};
			card.Widgets.Add(new Label
			{
				Text = "Delete Save",
				HorizontalAlignment = HorizontalAlignment.Center,
				TextColor = Color.Gold
			});
			card.Widgets.Add(new Label
			{
				Text = $"Delete save '{saveName}'? This cannot be undone.",
				HorizontalAlignment = HorizontalAlignment.Center,
				Wrap = true,
				Width = 700
			});

			var delete = new Button { Content = new Label { Text = "Delete" } };
			delete.Click += (_, _) =>
			{
				PQ.Saves.Delete(saveName);
				CloseDeleteConfirmation();
				_selectedSaveName = null;
				RefreshSaves();
			};
			var cancel = new Button { Content = new Label { Text = "Cancel" } };
			cancel.Click += (_, _) => CloseDeleteConfirmation();
			var buttonRow = new HorizontalStackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				Spacing = 16
			};
			buttonRow.Widgets.Add(delete);
			buttonRow.Widgets.Add(cancel);
			card.Widgets.Add(buttonRow);

			root.Widgets.Add(card);
			_deleteConfirmation = root;
			Widgets.Add(root);
		}

		private void CloseDeleteConfirmation()
		{
			if (_deleteConfirmation is null)
				return;

			Widgets.Remove(_deleteConfirmation);
			_deleteConfirmation = null;
		}

		private string GetSaveSummary(string name)
		{
			try
			{
				var data = PQ.Saves.LoadData(name, PQ.Data);
				var time = data.SavedAt == default
					? string.Empty
					: $" | {data.SavedAt.ToLocalTime():yyyy-MM-dd HH:mm}";
				return $"{name} — {data.Character.Name}, {data.Character.Ancestry.Name} {data.Character.Class.Name} (Level {data.Character.Level}){time}";
			}
			catch (Exception)
			{
				return $"{name} — Unreadable save";
			}
		}
	}
}
