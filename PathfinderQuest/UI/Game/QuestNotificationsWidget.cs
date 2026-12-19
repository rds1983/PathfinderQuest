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
		private const float MoveDurationSeconds = 0.8f;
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
			public bool Revealed { get; set; }
			public float FadeInElapsed { get; set; }
			public float TimeRemaining { get; set; }
			public float StartY { get; set; }
			public float CurrentY { get; set; }
			public float TargetY { get; set; }
			public float MoveElapsed { get; set; }
			public bool Moving { get; set; }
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
				Revealed = false,
				FadeInElapsed = 0f,
				TimeRemaining = LifetimeSeconds
			};
			_entries.Add(entry);
			while (_entries.Count > MaxEntries)
			{
				Widgets.Remove(_entries[0].Panel);
				_entries.RemoveAt(0);
			}

			panel.Opacity = 0f;
			UpdateTargetPositions(entry);
		}

		public void Update(float deltaSeconds)
		{
			if (deltaSeconds <= 0f)
				return;

			UpdateMovement(deltaSeconds);
			RevealNextEntry();

			var removed = false;
			for (var i = _entries.Count - 1; i >= 0; i--)
			{
				var entry = _entries[i];
				if (!entry.Revealed)
				{
					entry.Panel.Opacity = 0f;
					continue;
				}

				entry.FadeInElapsed += deltaSeconds;
				var isTop = i == 0;
				if (isTop && !entry.Moving && entry.FadeInElapsed >= FadeInSeconds)
					entry.TimeRemaining -= deltaSeconds;
				if (entry.TimeRemaining <= 0f)
				{
					Widgets.Remove(entry.Panel);
					_entries.RemoveAt(i);
					removed = true;
					continue;
				}

				var fadeIn = SmoothStep(Math.Clamp(entry.FadeInElapsed / FadeInSeconds, 0f, 1f));
				var fadeOut = isTop
					? SmoothStep(Math.Clamp(entry.TimeRemaining / FadeSeconds, 0f, 1f))
					: 1f;
				entry.Panel.Opacity = Math.Min(fadeIn, fadeOut);
			}

			if (removed)
				UpdateTargetPositions();
		}

		private void UpdateMovement(float deltaSeconds)
		{
			foreach (var entry in _entries)
			{
				if (!entry.Moving)
					continue;

				entry.MoveElapsed += deltaSeconds;
				var progress = Math.Clamp(entry.MoveElapsed / MoveDurationSeconds, 0f, 1f);
				entry.CurrentY = entry.StartY + (entry.TargetY - entry.StartY) * SmoothStep(progress);
				if (progress >= 1f)
				{
					entry.CurrentY = entry.TargetY;
					entry.Moving = false;
				}

				entry.Panel.Top = (int)MathF.Round(entry.CurrentY);
			}
		}

		private void RevealNextEntry()
		{
			for (var i = 0; i < _entries.Count; i++)
			{
				var entry = _entries[i];
				if (entry.Revealed)
					continue;

				for (var j = 0; j < i; j++)
				{
					var previous = _entries[j];
					if (!previous.Revealed
						|| previous.Moving
						|| previous.FadeInElapsed < FadeInSeconds)
					{
						return;
					}
				}

				entry.Revealed = true;
				entry.FadeInElapsed = 0f;
				entry.TimeRemaining = LifetimeSeconds;
				return;
			}
		}

		private void UpdateTargetPositions(Entry newEntry = null)
		{
			if (_entries.Count == 0)
				return;

			var totalHeight = _entries.Count * EntryHeight + (_entries.Count - 1) * (VerticalStep - EntryHeight);
			var startY = (WidgetHeight - totalHeight) * 0.5f;
			for (var i = 0; i < _entries.Count; i++)
			{
				var entry = _entries[i];
				var targetY = startY + i * VerticalStep;
				if (ReferenceEquals(entry, newEntry) || !entry.Revealed)
				{
					entry.StartY = targetY;
					entry.CurrentY = targetY;
					entry.TargetY = targetY;
					entry.MoveElapsed = 0f;
					entry.Moving = false;
					entry.Panel.Top = (int)MathF.Round(entry.CurrentY);
					continue;
				}

				if (Math.Abs(entry.TargetY - targetY) < 0.01f)
					continue;

				entry.StartY = entry.CurrentY;
				entry.TargetY = targetY;
				entry.MoveElapsed = 0f;
				entry.Moving = Math.Abs(entry.TargetY - entry.CurrentY) >= 0.5f;
				if (!entry.Moving)
					entry.CurrentY = entry.TargetY;
				entry.Panel.Top = (int)MathF.Round(entry.CurrentY);
			}
		}

		private static float SmoothStep(float value)
		{
			return value * value * (3f - 2f * value);
		}
	}
}
