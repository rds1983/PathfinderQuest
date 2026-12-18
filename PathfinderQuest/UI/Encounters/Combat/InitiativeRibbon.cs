using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	internal sealed class InitiativeRibbon : Panel
	{
		public const int RibbonWidth = 280;
		private const int RowHeight = 120;

		private sealed class RibbonRow
		{
			public Panel Widget { get; init; }
			public Label NameLabel { get; init; }
			public int SequenceIndex { get; init; }
			public Combatant Combatant { get; init; }
		}

		private readonly CombatEngine _engine;
		private readonly List<RibbonRow> _rows = new();
		private readonly Stopwatch _stopwatch = new();
		private bool _initialized;
		private Combatant _activeCombatant;
		private int _startIndex;
		private int _activeSequence;
		private float _offset;
		private float _targetOffset;
		private TimeSpan _lastRenderTime;

		public InitiativeRibbon(CombatEngine engine)
		{
			_engine = engine ?? throw new ArgumentNullException(nameof(engine));
			Width = RibbonWidth;
			HorizontalAlignment = HorizontalAlignment.Left;
			VerticalAlignment = VerticalAlignment.Stretch;
			ClipToBounds = true;
			_stopwatch.Start();
			_lastRenderTime = _stopwatch.Elapsed;
		}

		public void Sync(Combatant active)
		{
			if (!_initialized)
			{
				var order = _engine.TurnOrder;
				_startIndex = 0;
				for (var i = 0; i < order.Count; i++)
				{
					if (ReferenceEquals(order[i], active))
					{
						_startIndex = i;
						break;
					}
				}

				_activeCombatant = active;
				_activeSequence = 0;
				_offset = 0f;
				_targetOffset = 0f;
				EnsureRows(14);
				_initialized = true;
				UpdateAppearance(active);
				UpdatePositions();
				return;
			}

			if (active is not null && !ReferenceEquals(active, _activeCombatant))
			{
				var order = _engine.TurnOrder;
				var oldIndex = FindIndex(order, _activeCombatant);
				var newIndex = FindIndex(order, active);
				if (oldIndex >= 0 && newIndex >= 0)
				{
					var delta = (newIndex - oldIndex + order.Count) % order.Count;
					if (delta == 0)
						delta = order.Count;
					_activeSequence += delta;
				}

				_activeCombatant = active;
				_targetOffset = _activeSequence * RowHeight;
				EnsureRows(_activeSequence + 14);
			}

			UpdateAppearance(active);
		}

		public override void InternalRender(RenderContext context)
		{
			UpdateAnimation();
			base.InternalRender(context);
		}

		private void UpdateAnimation()
		{
			var now = _stopwatch.Elapsed;
			var deltaSeconds = (float)(now - _lastRenderTime).TotalSeconds;
			_lastRenderTime = now;
			if (deltaSeconds < 0f)
				deltaSeconds = 0f;
			if (deltaSeconds > 0.1f)
				deltaSeconds = 0.1f;

			if (Math.Abs(_targetOffset - _offset) < 0.5f)
			{
				if (_offset != _targetOffset)
				{
					_offset = _targetOffset;
					UpdatePositions();
				}
				return;
			}

			var factor = 1f - MathF.Exp(-14f * deltaSeconds);
			_offset += (_targetOffset - _offset) * factor;
			if (Math.Abs(_targetOffset - _offset) < 0.5f)
				_offset = _targetOffset;
			UpdatePositions();
		}

		private void EnsureRows(int neededCount)
		{
			var order = _engine.TurnOrder;
			while (_rows.Count < neededCount)
			{
				var sequenceIndex = _rows.Count;
				var combatant = order[(_startIndex + sequenceIndex) % order.Count];
				var row = CreateRow(combatant, sequenceIndex);
				Widgets.Add(row.Widget);
				_rows.Add(row);
			}
		}

		private RibbonRow CreateRow(Combatant combatant, int sequenceIndex)
		{
			var panel = new Panel
			{
				Width = RibbonWidth,
				Height = RowHeight,
				Left = 0,
				Top = sequenceIndex * RowHeight,
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top
			};

			var nameLabel = new Label
			{
				Text = combatant.Name,
				Width = RibbonWidth - 24,
				Left = 14,
				Top = 8,
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
				TextColor = Color.White
			};

			var portrait = new CombatPortrait(combatant, 64)
			{
				Left = (RibbonWidth - 64) / 2,
				Top = 34,
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top
			};

			panel.Widgets.Add(nameLabel);
			panel.Widgets.Add(portrait);
			return new RibbonRow
			{
				Widget = panel,
				NameLabel = nameLabel,
				SequenceIndex = sequenceIndex,
				Combatant = combatant
			};
		}

		private void UpdateAppearance(Combatant active)
		{
			foreach (var row in _rows)
			{
				var combatant = row.Combatant;
				row.NameLabel.TextColor = !combatant.IsAlive
					? Color.Gray
					: ReferenceEquals(combatant, active)
						? Color.Gold
						: combatant.Team == CombatTeam.Party ? Color.White : Color.LightCoral;
			}
		}

		private void UpdatePositions()
		{
			foreach (var row in _rows)
				row.Widget.Top = (int)MathF.Round(row.SequenceIndex * RowHeight - _offset);
		}

		private static int FindIndex(IReadOnlyList<Combatant> combatants, Combatant combatant)
		{
			for (var i = 0; i < combatants.Count; i++)
			{
				if (ReferenceEquals(combatants[i], combatant))
					return i;
			}
			return -1;
		}
	}
}
