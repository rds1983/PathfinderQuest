using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using PathfinderQuest.Data;

namespace PathfinderQuest.UI
{
	public partial class SaveNameScreen
	{
		private readonly Action<string> _onSave;
		private readonly Action _onCancel;
		private readonly List<(string Name, string Summary, Button Button, Label Label)> _saveRows = new();
		private string _selectedSaveName;
		private bool _newSaveMode;
		private Panel _confirmPanel;

		public SaveNameScreen(string title, string initialName, Action<string> onSave, Action onCancel)
		{
			ArgumentNullException.ThrowIfNull(onSave);
			ArgumentNullException.ThrowIfNull(onCancel);
			_onSave = onSave;
			_onCancel = onCancel;
			BuildUI();

			_labelTitle.Text = title;
			_labelError.Text = string.Empty;
			_buttonNewSave.Click += (_, _) => StartNewSave();
			_buttonSave.Click += (_, _) => TrySave();
			_buttonCancel.Click += (_, _) => _onCancel();
			RefreshSaves(initialName);
		}

		private void RefreshSaves(string preferredName)
		{
			_panelSaves.Widgets.Clear();
			_saveRows.Clear();
			var names = PQ.Saves.ListSaveNames();
			_labelEmpty.Text = names.Count == 0 ? "No saved games yet." : string.Empty;
			foreach (var name in names)
			{
				var capturedName = name;
				var summary = GetSaveSummary(name);
				var label = new Label { Text = summary };
				var button = new Button
				{
					Width = 1080,
					Content = label
				};
				button.Click += (_, _) => SelectExistingSave(capturedName);
				_saveRows.Add((name, summary, button, label));
				_panelSaves.Widgets.Add(button);
			}

			var matchingName = names.FirstOrDefault(name => string.Equals(name, preferredName?.Trim(), StringComparison.OrdinalIgnoreCase));
			if (matchingName is not null)
			{
				SelectExistingSave(matchingName);
			}
			else
			{
				_newSaveMode = true;
				_selectedSaveName = null;
				_textBox.Text = preferredName ?? string.Empty;
				_textBox.Enabled = true;
				UpdateSelection();
			}
		}

		private void SelectExistingSave(string name)
		{
			_newSaveMode = false;
			_selectedSaveName = name;
			_textBox.Text = name;
			_textBox.Enabled = false;
			_labelError.Text = string.Empty;
			UpdateSelection();
		}

		private void StartNewSave()
		{
			_newSaveMode = true;
			_selectedSaveName = null;
			_textBox.Text = string.Empty;
			_textBox.Enabled = true;
			_labelError.Text = string.Empty;
			UpdateSelection();
		}

		private void UpdateSelection()
		{
			foreach (var row in _saveRows)
			{
				var selected = !_newSaveMode && string.Equals(row.Name, _selectedSaveName, StringComparison.Ordinal);
				row.Label.Text = $"{(selected ? "> " : "  ")}{row.Summary}";
				row.Label.TextColor = selected ? Color.Gold : Color.White;
			}
		}

		private void TrySave()
		{
			_labelError.Text = string.Empty;
			string targetName;
			if (_newSaveMode)
			{
				targetName = _textBox.Text ?? string.Empty;
				if (!SaveStore.TryValidateName(targetName, out var error))
				{
					_labelError.Text = error;
					return;
				}
				targetName = SaveStore.NormalizeName(targetName);
			}
			else
			{
				if (string.IsNullOrWhiteSpace(_selectedSaveName))
				{
					_labelError.Text = "Select a save to overwrite or click New Save.";
					return;
				}
				targetName = _selectedSaveName;
			}

			var existingName = PQ.Saves.ListSaveNames()
				.FirstOrDefault(name => string.Equals(name, targetName, StringComparison.OrdinalIgnoreCase));
			if (existingName is not null)
			{
				ShowOverwriteConfirmation(existingName);
				return;
			}

			_onSave(targetName);
		}

		private void ShowOverwriteConfirmation(string existingName)
		{
			if (_confirmPanel is not null)
				return;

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
				Text = "Overwrite Save",
				HorizontalAlignment = HorizontalAlignment.Center,
				TextColor = Color.Gold
			});
			card.Widgets.Add(new Label
			{
				Text = $"Overwrite existing save '{existingName}'? This will replace its saved progress.",
				HorizontalAlignment = HorizontalAlignment.Center,
				Wrap = true,
				Width = 700
			});

			var overwrite = new Button { Content = new Label { Text = "Overwrite" } };
			overwrite.Click += (_, _) =>
			{
				CloseConfirmation();
				_onSave(SaveStore.NormalizeName(existingName));
			};
			var cancel = new Button { Content = new Label { Text = "Cancel" } };
			cancel.Click += (_, _) => CloseConfirmation();
			var buttonRow = new HorizontalStackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				Spacing = 16
			};
			buttonRow.Widgets.Add(overwrite);
			buttonRow.Widgets.Add(cancel);
			card.Widgets.Add(buttonRow);

			root.Widgets.Add(card);
			_confirmPanel = root;
			Widgets.Add(root);
		}

		private void CloseConfirmation()
		{
			if (_confirmPanel is null)
				return;

			Widgets.Remove(_confirmPanel);
			_confirmPanel = null;
		}

		private string GetSaveSummary(string name)
		{
			try
			{
				var data = PQ.Saves.LoadData(name, PQ.Data);
				var time = data.SavedAt == default
					? string.Empty
					: $"{data.SavedAt.ToLocalTime():yyyy-MM-dd HH:mm}";
				return string.IsNullOrEmpty(time)
					? $"{name} — {data.Character.Name}, {data.Character.Ancestry.Name} {data.Character.Class.Name} (Level {data.Character.Level})"
					: $"{name} — {data.Character.Name}, {data.Character.Ancestry.Name} {data.Character.Class.Name} (Level {data.Character.Level}) | {time}";
			}
			catch (Exception)
			{
				return $"{name} — Unreadable save";
			}
		}
	}
}
