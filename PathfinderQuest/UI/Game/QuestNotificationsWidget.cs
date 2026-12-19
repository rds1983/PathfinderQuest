using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;

namespace PathfinderQuest.UI
{
	internal sealed class QuestNotificationsWidget : VerticalStackPanel
	{
		private const float LifetimeSeconds = 7f;
		private const float FadeSeconds = 3f;
		private const int MaxEntries = 5;
		private const string ToastFont = "default-font:48";

		private sealed class Entry
		{
			public Panel Panel { get; init; }
			public float TimeRemaining { get; set; }
		}

		private readonly List<Entry> _entries = new();

		public QuestNotificationsWidget()
		{
			Spacing = 10;
			Width = 1400;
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
				HorizontalAlignment = HorizontalAlignment.Center
			};
			var panel = new Panel
			{
				Width = 1300,
				Padding = new Thickness(24, 12),
				Background = new SolidBrush("#10131FCC"),
				HorizontalAlignment = HorizontalAlignment.Center
			};
			panel.Widgets.Add(label);
			Widgets.Add(panel);
			_entries.Add(new Entry { Panel = panel, TimeRemaining = LifetimeSeconds });
			while (_entries.Count > MaxEntries)
			{
				Widgets.Remove(_entries[0].Panel);
				_entries.RemoveAt(0);
			}
		}

		public void Update(float deltaSeconds)
		{
			if (deltaSeconds <= 0f)
				return;

			for (var i = _entries.Count - 1; i >= 0; i--)
			{
				var entry = _entries[i];
				entry.TimeRemaining -= deltaSeconds;
				if (entry.TimeRemaining <= 0f)
				{
					Widgets.Remove(entry.Panel);
					_entries.RemoveAt(i);
					continue;
				}

				entry.Panel.Opacity = Math.Clamp(entry.TimeRemaining / FadeSeconds, 0f, 1f);
			}
		}
	}
}
