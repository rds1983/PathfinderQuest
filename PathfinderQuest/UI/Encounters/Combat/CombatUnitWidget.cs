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
		private enum AnimationKind
		{
			None,
			Attack,
			Cast,
			Hit,
			Heal
		}

		public const int UnitWidth = 170;
		public const int UnitHeight = 116;

		private readonly System.Diagnostics.Stopwatch _stopwatch = new();
		private readonly Label _nameLabel;
		private readonly CombatPortrait _portrait;
		private IBrush _baseBorder;
		private Thickness _baseBorderThickness;
		private AnimationKind _animationKind;
		private int _animationDirection;
		private int _baseLeft;
		private int _baseTop;
		private TimeSpan _animationStart;
		private float _animationDuration;

		public Combatant Combatant { get; }

		public CombatUnitWidget(Combatant combatant, CombatScreen screen, bool isActive, bool isTargetable)
		{
			ArgumentNullException.ThrowIfNull(combatant);
			ArgumentNullException.ThrowIfNull(screen);
			Combatant = combatant;
			Width = UnitWidth;
			Height = UnitHeight;
			Spacing = 2;
			_stopwatch.Start();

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
			_nameLabel = new Label
			{
				Text = combatant.Name,
				HorizontalAlignment = HorizontalAlignment.Center,
				TextAlign = TextHorizontalAlignment.Center,
				TextColor = nameColor
			};

			_portrait = new CombatPortrait(combatant, 64)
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

			Widgets.Add(_nameLabel);
			Widgets.Add(_portrait);
			Widgets.Add(barTrack);

			var tooltip = $"{combatant.Name} — HP {combatant.CurrentHitPoints}/{combatant.MaxHitPoints} | AC {screen.Engine.GetEffectiveArmorClass(combatant)}";
			Tooltip = tooltip;
			_nameLabel.Tooltip = tooltip;
			_portrait.Tooltip = tooltip;

			WireClick(this, screen);
			WireClick(_nameLabel, screen);
			WireClick(_portrait, screen);
			WireClick(barTrack, screen);
			WireClick(fill, screen);
		}

		public void PlayAttack()
		{
			StartAnimation(AnimationKind.Attack, 0.42f, Combatant.Team == CombatTeam.Party ? 1 : -1, 0f);
		}

		public void PlayCast()
		{
			StartAnimation(AnimationKind.Cast, 0.45f, Combatant.Team == CombatTeam.Party ? 1 : -1, 0f);
		}

		public void PlayHit(float delaySeconds = 0f)
		{
			StartAnimation(AnimationKind.Hit, 0.36f, 0, delaySeconds);
		}

		public void PlayHeal()
		{
			StartAnimation(AnimationKind.Heal, 0.5f, 0, 0f);
		}

		public override void InternalRender(RenderContext context)
		{
			UpdateAnimation();
			base.InternalRender(context);
		}

		private void StartAnimation(AnimationKind kind, float duration, int direction, float delaySeconds)
		{
			_baseLeft = Left;
			_baseTop = Top;
			_baseBorder = Border;
			_baseBorderThickness = BorderThickness;
			_animationKind = kind;
			_animationDirection = direction;
			_animationDuration = duration;
			_animationStart = _stopwatch.Elapsed + TimeSpan.FromSeconds(delaySeconds);
			Background = kind switch
			{
				AnimationKind.Cast => new SolidBrush("#FFD70033"),
				AnimationKind.Hit => new SolidBrush("#FF3B3055"),
				AnimationKind.Heal => new SolidBrush("#45E06A33"),
				_ => null
			};
			if (kind == AnimationKind.Hit)
			{
				Border = new SolidBrush("#FF3B30");
				BorderThickness = new Thickness(2);
			}
		}

		private void UpdateAnimation()
		{
			if (_animationKind == AnimationKind.None)
				return;

			var elapsed = (_stopwatch.Elapsed - _animationStart).TotalSeconds;
			if (elapsed < 0)
				return;

			var t = (float)(elapsed / _animationDuration);
			if (t >= 1f)
			{
				_animationKind = AnimationKind.None;
				Left = _baseLeft;
				Top = _baseTop;
				Background = null;
				Border = _baseBorder;
				BorderThickness = _baseBorderThickness;
				return;
			}

			switch (_animationKind)
			{
				case AnimationKind.Attack:
					Left = _baseLeft + (int)MathF.Round(_animationDirection * MathF.Sin(t * MathF.PI) * 54f);
					break;
				case AnimationKind.Cast:
					Left = _baseLeft + (int)MathF.Round(_animationDirection * MathF.Sin(t * MathF.PI) * 16f);
					break;
				case AnimationKind.Hit:
					Left = _baseLeft + (int)MathF.Round(MathF.Sin(t * MathF.PI * 5f) * 9f * (1f - t));
					Top = _baseTop - (int)MathF.Round(MathF.Sin(t * MathF.PI) * 5f);
					break;
				case AnimationKind.Heal:
					Top = _baseTop - (int)MathF.Round(MathF.Sin(t * MathF.PI) * 6f);
					break;
			}
		}

		private void WireClick(Widget widget, CombatScreen screen)
		{
			widget.TouchDown += (_, _) => screen.OnUnitClicked(Combatant);
		}
	}
}
