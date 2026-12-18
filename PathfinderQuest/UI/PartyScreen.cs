using System;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class PartyScreen
	{
		private readonly Party _party;
		private Widget _childWindow;

		public PartyScreen()
		{
			_party = PQ.Party;
			BuildUI();

			_buttonClose.Click += (_, _) => PQ.GameView.CloseOverlay();
			Refresh();
		}

		private void Refresh()
		{
			_labelTitle.Text = $"Party ({_party.Members.Count}/{_party.MaxSize})";
			RebuildRoster();
		}

		private void RebuildRoster()
		{
			_panelRoster.Widgets.Clear();
			for (var i = 0; i < _party.Members.Count; i++)
			{
				var index = i;
				var member = _party.Members[index];
				var row = new HorizontalStackPanel { Spacing = 10, Width = 1420 };

				var portrait = new Image
				{
					Width = 64,
					Height = 64,
					ResizeMode = ImageResizeMode.KeepAspectRatio,
					VerticalAlignment = VerticalAlignment.Center
				};
				var portraitId = $"portrait-{member.Class.Id}";
				if (PQ.PortraitAtlas is not null && PQ.PortraitAtlas.Regions.TryGetValue(portraitId, out var region))
					portrait.Renderable = region;
				row.Widgets.Add(portrait);

				var info = new VerticalStackPanel
				{
					Spacing = 2,
					Width = 580,
					VerticalAlignment = VerticalAlignment.Center
				};
				info.Widgets.Add(new Label { Text = member.Name, TextColor = Color.Gold });
				info.Widgets.Add(new Label { Text = $"{member.Ancestry.Name} {member.Class.Name} — Level {member.Level}" });
				info.Widgets.Add(new Label
				{
					Text = $"HP {member.MaxHitPoints} | AC {member.ArmorClass}",
					TextColor = Color.LightGray
				});
				row.Widgets.Add(info);

				var characterButton = new Button
				{
					Width = 150,
					Content = new Label { Text = "Character" }
				};
				characterButton.Click += (_, _) => OpenChildWindow(new PartyCharacterScreen(member, CloseChildWindow));
				row.Widgets.Add(characterButton);

				var equipmentButton = new Button
				{
					Width = 150,
					Content = new Label { Text = "Equipment" }
				};
				equipmentButton.Click += (_, _) => OpenChildWindow(new PartyEquipmentScreen(member, CloseChildWindow));
				row.Widgets.Add(equipmentButton);

				var moveDown = new Button
				{
					Width = 165,
					Enabled = index > 0 && index < _party.Members.Count - 1,
					Content = new Label { Text = "Move Down" }
				};
				moveDown.Click += (_, _) => MoveMember(index, 1);
				row.Widgets.Add(moveDown);

				var moveUp = new Button
				{
					Width = 150,
					Enabled = index > 1,
					Content = new Label { Text = "Move Up" }
				};
				moveUp.Click += (_, _) => MoveMember(index, -1);
				row.Widgets.Add(moveUp);

				_panelRoster.Widgets.Add(row);
			}
		}

		private void MoveMember(int memberIndex, int offset)
		{
			if (memberIndex <= 0 || memberIndex - 1 >= _party.CompanionIds.Count)
				return;

			var companionId = _party.CompanionIds[memberIndex - 1];
			if (_party.TryMoveCompanion(companionId, offset))
			{
				_labelStatus.Text = string.Empty;
				Refresh();
				PQ.SavePartyState();
			}
		}

		private void OpenChildWindow(Widget window)
		{
			if (_childWindow is not null)
				return;

			_childWindow = window;
			window.HorizontalAlignment = HorizontalAlignment.Stretch;
			window.VerticalAlignment = VerticalAlignment.Stretch;
			Widgets.Add(window);
		}

		private void CloseChildWindow()
		{
			if (_childWindow is null)
				return;

			Widgets.Remove(_childWindow);
			_childWindow = null;
			Refresh();
		}

		public bool CloseChildIfOpen()
		{
			if (_childWindow is null)
				return false;

			CloseChildWindow();
			return true;
		}
	}
}
