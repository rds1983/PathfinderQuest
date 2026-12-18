using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;

namespace PathfinderQuest.UI
{
	internal sealed class CombatFloatingText : Label
	{
		private readonly Stopwatch _stopwatch = new();
		private readonly int _baseTop;
		private readonly float _durationSeconds;
		private TimeSpan _start;

		public bool IsFinished { get; private set; }

		public CombatFloatingText(string text, Color color, int left, int top, float delaySeconds = 0f)
		{
			Text = text;
			TextColor = color;
			Left = left;
			Top = top;
			_baseTop = top;
			_durationSeconds = 0.95f;
			HorizontalAlignment = HorizontalAlignment.Left;
			VerticalAlignment = VerticalAlignment.Top;
			_stopwatch.Start();
			_start = _stopwatch.Elapsed + TimeSpan.FromSeconds(delaySeconds);
		}

		public override void InternalRender(RenderContext context)
		{
			if (IsFinished)
				return;

			var elapsed = (_stopwatch.Elapsed - _start).TotalSeconds;
			if (elapsed < 0)
				return;

			var t = (float)(elapsed / _durationSeconds);
			if (t >= 1f)
			{
				IsFinished = true;
				Visible = false;
				return;
			}

			Top = _baseTop - (int)MathF.Round(42f * t);
			Opacity = Math.Max(0f, 1f - t * t);
			base.InternalRender(context);
		}
	}
}
