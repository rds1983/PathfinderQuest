using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;

namespace PathfinderQuest.UI
{
	internal sealed class QuestNotificationsWidget : Panel
	{
		private const float LifetimeSeconds = 7f;
		private const float FadeInSeconds = 1f;
		private const float FadeSeconds = 3f;
		private const int MaxEntries = 5;
		private const int WidgetWidth = 1400;
		private const int EntryWidth = 1300;
		private const int EntryHeight = 88;
		private const int VerticalStep = 104;
		private const int WidgetHeight = MaxEntries * VerticalStep;
		private const string ToastFont = "default-font:48";

		private sealed class Entry
		{
			public Panel Panel { get; init; }
			public float Age { get; set; }
			public float TimeRemaining { get; set; }
			public float CurrentY { get; set; }
			public float TargetY { get; set; }
		}

		private readonly List<Entry> _entries = new();

		public QuestNotificationsWidget()
		{
			Width = WidgetWidth;
			Height = WidgetHeight;
			HorizontalAlignment = HorizontalAlignment.Center;
			VerticalAlignment = VerticalAlignment.Center;
		}

		public int Count => _entries.Count;

		public void Enqueue(string message)
		{
			if (string.IsNullOrWhiteSpace(message))
				return;

			var label = new Label
			{
				Text = message,
				Wrap = true,
				Width = 1240,
				Font = MyraAssets.LoadFont(ToastFont),
				TextColor = new Color(250, 244, 220, 255),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			var panel = new Panel
			{
				Width = EntryWidth,
				Height = EntryHeight,
				Left = (WidgetWidth - EntryWidth) / 2,
				Background = new SolidBrush("#10131FCC"),
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top
			};
			panel.Widgets.Add(label);
			Widgets.Add(panel);

			var entry = new Entry
			{
				Panel = panel,
				TimeRemaining = LifetimeSeconds,
				Age = 0f
			};
			_entries.Add(entry);
			while (_entries.Count > MaxEntries)
			{
				Widgets.Remove(_entries[0].Panel);
				_entries.RemoveAt(0);
			}

			UpdateTargetPositions();
			entry.CurrentY = entry.TargetY;
			entry.Panel.Top = (int)MathF.Round(entry.CurrentY);
			entry.Panel.Opacity = 0f;
		}

		public void Update(float deltaSeconds)
		{
			if (deltaSeconds <= 0f)
				return;

			var removed = false;
			for (var i = _entries.Count - 1; i >= 0; i--)
			{
				var entry = _entries[i];
				entry.Age += deltaSeconds;
				entry.TimeRemaining -= deltaSeconds;
				if (entry.TimeRemaining <= 0f)
				{
					Widgets.Remove(entry.Panel);
					_entries.RemoveAt(i);
					removed = true;
					continue;
				}

				var fadeIn = SmoothStep(Math.Clamp(entry.Age / FadeInSeconds, 0f, 1f));
				var fadeOut = SmoothStep(Math.Clamp(entry.TimeRemaining / FadeSeconds, 0f, 1f));
				entry.Panel.Opacity = Math.Min(fadeIn, fadeOut);

				var factor = 1f - MathF.Exp(-14f * deltaSeconds);
				entry.CurrentY += (entry.TargetY - entry.CurrentY) * factor;
				if (Math.Abs(entry.TargetY - entry.CurrentY) < 0.5f)
					entry.CurrentY = entry.TargetY;
				entry.Panel.Top = (int)MathF.Round(entry.CurrentY);
			}

			if (removed)
				UpdateTargetPositions();
		}

		private void UpdateTargetPositions()
		{
			if (_entries.Count == 0)
				return;

			var totalHeight = _entries.Count * EntryHeight + (_entries.Count - 1) * (VerticalStep - EntryHeight);
			var startY = (WidgetHeight - totalHeight) * 0.5f;
			for (var i = 0; i < _entries.Count; i++)
				_entries[i].TargetY = startY + i * VerticalStep;
		}

		private static float SmoothStep(float value)
		{
			return value * value * (3f - 2f * value);
		}
	}
}
