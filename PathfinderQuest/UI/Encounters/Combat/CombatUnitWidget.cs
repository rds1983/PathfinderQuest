using System;
using FontStashSharp.RichText;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	internal sealed class CombatUnitWidget : VerticalStackPanel
	{
		public const int UnitWidth = 170;
		public const int UnitHeight = 116;

		public Combatant Combatant { get; }

		public CombatUnitWidget(Combatant combatant, CombatScreen screen, bool isActive, bool isTargetable)
		{
			ArgumentNullException.ThrowIfNull(combatant);
			ArgumentNullException.ThrowIfNull(screen);
			Combatant = combatant;
			Width = UnitWidth;
			Height = UnitHeight;
			Spacing = 2;

			if (isTargetable)
			{
				Border = new SolidBrush("#6ADE6A");
				BorderThickness = new Thickness(2);
			}

			var nameColor = isTargetable
				? Color.LightGreen
				: isActive
					? Color.Gold
					: combatant.Team == CombatTeam.Party ? Color.White : Color.LightCoral;
			var nameLabel = new Label
			{
				Text = combatant.Name,
				HorizontalAlignment = HorizontalAlignment.Center,
				TextAlign = TextHorizontalAlignment.Center,
				TextColor = nameColor
			};

			var portrait = new CombatPortrait(combatant, 64)
			{
				HorizontalAlignment = HorizontalAlignment.Center
			};

			var barWidth = 110;
			var barHeight = 12;
			var barTrack = new Panel
			{
				Width = barWidth,
				Height = barHeight,
				Background = new SolidBrush("#1B1F28"),
				Border = new SolidBrush("#AEB6C2"),
				BorderThickness = new Thickness(1),
				HorizontalAlignment = HorizontalAlignment.Center
			};
			var ratio = combatant.MaxHitPoints <= 0 ? 0f : Math.Clamp((float)combatant.CurrentHitPoints / combatant.MaxHitPoints, 0f, 1f);
			var fill = new Panel
			{
				Width = (int)MathF.Round((barWidth - 4) * ratio),
				Height = barHeight - 4,
				Background = new SolidBrush("#4CC552"),
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
				Left = 2,
				Top = 2
			};
			barTrack.Widgets.Add(fill);

			Widgets.Add(nameLabel);
			Widgets.Add(portrait);
			Widgets.Add(barTrack);

			var tooltip = $"{combatant.Name} — HP {combatant.CurrentHitPoints}/{combatant.MaxHitPoints} | AC {screen.Engine.GetEffectiveArmorClass(combatant)}";
			Tooltip = tooltip;
			nameLabel.Tooltip = tooltip;
			portrait.Tooltip = tooltip;

			WireClick(this, screen);
			WireClick(nameLabel, screen);
			WireClick(portrait, screen);
			WireClick(barTrack, screen);
			WireClick(fill, screen);
		}

		private void WireClick(Widget widget, CombatScreen screen)
		{
			widget.TouchDown += (_, _) => screen.OnUnitClicked(Combatant);
		}
	}
}
