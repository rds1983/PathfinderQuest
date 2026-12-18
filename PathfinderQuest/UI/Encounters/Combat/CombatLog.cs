using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	internal sealed class CombatLog : Panel
	{
		private const int LineHeight = 26;
		private const int VisibleLines = 5;
		private const int LineWidth = 1560;

		private readonly List<Label> _rows = new();
		private readonly Stopwatch _stopwatch = new();
		private float _offset;
		private float _targetOffset;
		private TimeSpan _lastRenderTime;

		public CombatLog()
		{
			HorizontalAlignment = HorizontalAlignment.Left;
			VerticalAlignment = VerticalAlignment.Bottom;
			Width = 1580;
			Height = 160;
			Padding = new Thickness(10);
			Background = new SolidBrush("#0E1220");
			ClipToBounds = true;
			_stopwatch.Start();
			_lastRenderTime = _stopwatch.Elapsed;
		}

		public void AddLine(string line)
		{
			if (string.IsNullOrWhiteSpace(line))
				return;

			var index = _rows.Count;
			var row = new Label
			{
				Text = line,
				Width = LineWidth,
				Height = LineHeight,
				Left = 0,
				Top = (int)MathF.Round(index * LineHeight - _offset),
				TextColor = Color.LightGray,
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top
			};
			Widgets.Add(row);
			_rows.Add(row);
			_targetOffset = Math.Max(0, (_rows.Count - VisibleLines) * LineHeight);
		}

		public void AddAiAction(EnemyAiAction action)
		{
			AddLine(FormatAiAction(action));
		}

		public void AddStrikeResult(CombatStrikeResult result)
		{
			AddLine(FormatStrikeResult(result));
		}

		public void AddAbilityResult(CombatAbilityResult result)
		{
			AddLine(FormatAbilityResult(result));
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

		private void UpdatePositions()
		{
			for (var i = 0; i < _rows.Count; i++)
				_rows[i].Top = (int)MathF.Round(i * LineHeight - _offset);
		}

		private static string FormatAiAction(EnemyAiAction action)
		{
			return action.Kind switch
			{
				EnemyAiActionKind.Move => $"{action.Actor.Name} moves to ({action.ToX},{action.ToY}).",
				EnemyAiActionKind.Strike => FormatStrikeResult(action.Strike),
				EnemyAiActionKind.Ability => FormatAbilityResult(action.Ability),
				_ => $"{action.Actor.Name} acts."
			};
		}

		private static string FormatStrikeResult(CombatStrikeResult result)
		{
			var line = $"{result.Attacker.Name} uses {result.Attack.Name} on {result.Target.Name}: {DegreeText(result.Check.Degree)}";
			if (result.Damage > 0)
				line += $", {result.Damage} damage";
			line += $". {result.Target.Name} HP {result.Target.CurrentHitPoints}/{result.Target.MaxHitPoints}.";
			if (result.TargetDefeated)
				line += $" {result.Target.Name} defeated!";
			return line;
		}

		private static string FormatAbilityResult(CombatAbilityResult result)
		{
			var ability = result.Ability;
			var verb = ability.Kind == CombatAbilityKind.Spell ? "casts" : "uses";
			var targetName = result.Target.Name;
			string line;
			if (ability.Resolution == CombatAbilityResolution.Save && result.Check is not null)
			{
				var saveName = ability.Save?.ToString() ?? "Save";
				line = $"{result.Caster.Name} {verb} {ability.Name} on {targetName} ({saveName} save): {DegreeText(result.Check.Degree)}";
			}
			else if (ability.Resolution == CombatAbilityResolution.Attack && result.Check is not null)
			{
				line = $"{result.Caster.Name} {verb} {ability.Name} on {targetName}: {DegreeText(result.Check.Degree)}";
			}
			else
			{
				line = $"{result.Caster.Name} {verb} {ability.Name} on {targetName}";
			}

			var effects = new List<string>();
			if (result.Damage > 0)
				effects.Add($"{result.Damage} {ability.DamageType} damage");
			if (result.Healing > 0)
				effects.Add($"heals {result.Healing} HP");
			if (result.AppliedConditions.Length > 0)
				effects.Add($"conditions: {string.Join(", ", result.AppliedConditions)}");
			if (effects.Count > 0)
				line += $": {string.Join(", ", effects)}";
			line += $". {targetName} HP {result.Target.CurrentHitPoints}/{result.Target.MaxHitPoints}.";
			if (result.TargetDefeated)
				line += $" {targetName} defeated!";
			return line;
		}

		private static string DegreeText(CombatDegreeOfSuccess degree)
		{
			return degree switch
			{
				CombatDegreeOfSuccess.CriticalSuccess => "Critical Success",
				CombatDegreeOfSuccess.Success => "Success",
				CombatDegreeOfSuccess.Failure => "Failure",
				_ => "Critical Failure"
			};
		}
	}
}
