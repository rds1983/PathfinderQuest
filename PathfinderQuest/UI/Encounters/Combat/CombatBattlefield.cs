using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	internal sealed class CombatBattlefield : Panel
	{
		private readonly CombatScreen _screen;
		private readonly CombatEngine _engine;
		private readonly List<CombatUnitWidget> _unitWidgets = new();
		private readonly List<CombatFloatingText> _floatingTexts = new();

		public CombatBattlefield(CombatScreen screen)
		{
			_screen = screen ?? throw new ArgumentNullException(nameof(screen));
			_engine = screen.Engine;
			HorizontalAlignment = HorizontalAlignment.Stretch;
			VerticalAlignment = VerticalAlignment.Stretch;
			ClipToBounds = true;
		}

		public void Rebuild()
		{
			foreach (var widget in _unitWidgets)
				Widgets.Remove(widget);
			_unitWidgets.Clear();

			var viewportWidth = PQ.GraphicsDevice.Viewport.Width;
			var viewportHeight = PQ.GraphicsDevice.Viewport.Height;
			var mainWidth = viewportWidth - InitiativeRibbon.RibbonWidth;
			var partyColumnLeft = InitiativeRibbon.RibbonWidth + Math.Max(60, (int)(mainWidth * 0.16f) - CombatUnitWidget.UnitWidth / 2);
			var enemyColumnLeft = InitiativeRibbon.RibbonWidth + (int)(mainWidth * 0.84f) - CombatUnitWidget.UnitWidth / 2;
			var usableHeight = viewportHeight - 170;

			var partyMembers = _engine.Combatants.Where(combatant => combatant.Team == CombatTeam.Party && combatant.IsAlive).ToList();
			var enemies = _engine.Combatants.Where(combatant => combatant.Team == CombatTeam.Enemies && combatant.IsAlive).ToList();
			PlaceColumn(partyMembers, partyColumnLeft, usableHeight);
			PlaceColumn(enemies, enemyColumnLeft, usableHeight);
		}

		public CombatUnitWidget FindUnit(Combatant combatant)
		{
			return _unitWidgets.FirstOrDefault(widget => ReferenceEquals(widget.Combatant, combatant));
		}

		public void ShowFloatingText(Combatant target, string text, Color color)
		{
			if (target is null || string.IsNullOrWhiteSpace(text))
				return;

			var unit = FindUnit(target);
			if (unit is null)
				return;

			var left = Math.Max(InitiativeRibbon.RibbonWidth + 6, unit.Left + CombatUnitWidget.UnitWidth / 2 - Math.Min(90, text.Length * 7));
			var floating = new CombatFloatingText(text, color, left, unit.Top - 4);
			Widgets.Add(floating);
			_floatingTexts.Add(floating);
		}

		public override void InternalRender(RenderContext context)
		{
			for (var i = _floatingTexts.Count - 1; i >= 0; i--)
			{
				if (!_floatingTexts[i].IsFinished)
					continue;
				Widgets.Remove(_floatingTexts[i]);
				_floatingTexts.RemoveAt(i);
			}

			base.InternalRender(context);
		}

		private void PlaceColumn(IReadOnlyList<Combatant> combatants, int left, int usableHeight)
		{
			if (combatants.Count == 0)
				return;

			var gap = combatants.Count <= 4 ? 120 : 30;
			var total = combatants.Count * CombatUnitWidget.UnitHeight + (combatants.Count - 1) * gap;
			var startY = Math.Max(64, (usableHeight - total) / 2 + 30);
			for (var i = 0; i < combatants.Count; i++)
			{
				var top = startY + i * (CombatUnitWidget.UnitHeight + gap);
				var combatant = combatants[i];
				var widget = new CombatUnitWidget(
					combatant,
					_screen,
					ReferenceEquals(combatant, _engine.ActiveCombatant),
					_screen.IsValidTargetForCurrentMode(combatant))
				{
					Left = left,
					Top = top,
					HorizontalAlignment = HorizontalAlignment.Left,
					VerticalAlignment = VerticalAlignment.Top
				};
				Widgets.Add(widget);
				_unitWidgets.Add(widget);
			}
		}
	}
}
