using System;
using System.Collections.Generic;
using System.Linq;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class CharacterBoostsStep
	{
		private readonly CharacterCreationState _state;
		private readonly Dictionary<Ability, (Label Score, Button Minus, Button Plus)> _rows = new();

		public CharacterBoostsStep(CharacterCreationState state)
		{
			ArgumentNullException.ThrowIfNull(state);
			_state = state;
			BuildUI();

			foreach (var ability in Enum.GetValues<Ability>())
			{
				var abilityCopy = ability;
				var row = new HorizontalStackPanel { Spacing = 12 };
				row.Widgets.Add(new Label { Text = ability.ToString(), Width = 230 });

				var score = new Label { Width = 220 };
				var minus = new Button
				{
					Content = new Label
					{
						Text = "-",
						HorizontalAlignment = HorizontalAlignment.Center,
						VerticalAlignment = VerticalAlignment.Center
					},
					Width = 56
				};
				var plus = new Button
				{
					Content = new Label
					{
						Text = "+",
						HorizontalAlignment = HorizontalAlignment.Center,
						VerticalAlignment = VerticalAlignment.Center
					},
					Width = 56
				};

				minus.Click += (_, _) =>
				{
					if (_state.CanRemoveAbilityBoost(abilityCopy))
					{
						_state.RemoveAbilityBoost(abilityCopy);
						Refresh();
					}
				};
				plus.Click += (_, _) =>
				{
					if (_state.CanAddAbilityBoost(abilityCopy))
					{
						_state.AddAbilityBoost(abilityCopy);
						Refresh();
					}
				};

				row.Widgets.Add(score);
				row.Widgets.Add(minus);
				row.Widgets.Add(plus);
				_panelAbilities.Widgets.Add(row);
				_rows[ability] = (score, minus, plus);
			}

			Refresh();
		}

		public void Refresh()
		{
			var scores = _state.PreviewAbilityScores();
			var ancestryOption = _state.FreeAncestryBoostPoints > 0
				? $"ancestry {_state.FreeAncestryBoostPoints} + "
				: string.Empty;
			_labelPoints.Text =
				$"Ability points remaining: {_state.RemainingAbilityBoostPoints} / {_state.TotalAbilityBoostPoints} " +
				$"({ancestryOption}free {CharacterBuilder.FreeAbilityBoostCount})";
			_labelSources.Text = BuildSourcesText();

			foreach (var ability in Enum.GetValues<Ability>())
			{
				var row = _rows[ability];
				var modifier = scores.GetModifier(ability);
				row.Score.Text = $"{scores[ability]} ({FormatModifier(modifier)})";
				row.Minus.Enabled = _state.CanRemoveAbilityBoost(ability);
				row.Plus.Enabled = _state.CanAddAbilityBoost(ability);
			}

			_labelDerived.Text =
				$"HP: {_state.PreviewMaxHitPoints} | AC: {_state.PreviewArmorClass}\n" +
				$"Fortitude: {_state.PreviewFortitude} | Reflex: {_state.PreviewReflex} | Will: {_state.PreviewWill} | Perception: {_state.PreviewPerception}";
		}

		private string BuildSourcesText()
		{
			var ancestry = _state.Ancestry;
			var background = _state.Background;
			var characterClass = _state.Class;
			var lines = new List<string> { "Ability point sources:" };

			var ancestryParts = new List<string>();
			if (ancestry.AbilityBoosts.Length > 0)
				ancestryParts.Add($"boosts {FormatAbilityList(ancestry.AbilityBoosts, "+2")}");
			if (ancestry.AbilityFlaws.Length > 0)
				ancestryParts.Add($"flaws {FormatAbilityList(ancestry.AbilityFlaws, "-2")}");
			if (ancestry.FreeAbilityBoosts > 0)
				ancestryParts.Add($"free points +{ancestry.FreeAbilityBoosts}");
			if (ancestryParts.Count > 0)
				lines.Add($"Ancestry {ancestry.Name}: {string.Join("; ", ancestryParts)}");

			if (background.AbilityBoosts.Length > 0)
				lines.Add($"Background {background.Name}: {FormatAbilityList(background.AbilityBoosts, "+2")}");

			lines.Add($"Class {characterClass.Name} key ability ({_state.KeyAbility}): +2");
			lines.Add($"Free ability points: +{CharacterBuilder.FreeAbilityBoostCount}");
			return string.Join("\n", lines);
		}

		private static string FormatAbilityList(Ability[] abilities, string sign)
		{
			return string.Join(", ", abilities.Select(ability => $"{sign} {ability}"));
		}

		private static string FormatModifier(int modifier)
		{
			return modifier >= 0 ? $"+{modifier}" : modifier.ToString();
		}
	}
}
