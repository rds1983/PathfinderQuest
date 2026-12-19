using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	internal sealed class CombatActionPointsWidget : HorizontalStackPanel
	{
		private const int MaxActions = 3;

		private readonly CombatEngine _engine;
		private readonly Label _label;
		private readonly List<Panel> _pips = new();

		public CombatActionPointsWidget(CombatEngine engine)
		{
			_engine = engine ?? throw new ArgumentNullException(nameof(engine));
			Spacing = 4;
			VerticalAlignment = VerticalAlignment.Center;
			Padding = new Thickness(10, 0, 2, 0);

			_label = new Label
			{
				TextColor = Color.Gold,
				VerticalAlignment = VerticalAlignment.Center
			};
			Widgets.Add(_label);

			for (var i = 0; i < MaxActions; i++)
			{
				var pip = new Panel
				{
					Width = 14,
					Height = 14,
					VerticalAlignment = VerticalAlignment.Center,
					Border = new SolidBrush("#AEB6C2"),
					BorderThickness = new Thickness(1)
				};
				Widgets.Add(pip);
				_pips.Add(pip);
			}

			Refresh();
		}

		public void Refresh()
		{
			var remaining = Math.Clamp(_engine.ActionsRemaining, 0, MaxActions);
			_label.Text = $"Actions {remaining}/{MaxActions}";
			for (var i = 0; i < _pips.Count; i++)
			{
				_pips[i].Background = new SolidBrush(i < remaining ? "#FFD700" : "#2A3042");
				_pips[i].Tooltip = i < remaining ? "Action available" : "Action spent";
			}
		}
	}
}
