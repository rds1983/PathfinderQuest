using System;
using System.Collections.Generic;
using System.Linq;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class CharacterAncestryStep
	{
		private readonly CharacterCreationState _state;
		private bool _updating;

		public CharacterAncestryStep(CharacterCreationState state)
		{
			ArgumentNullException.ThrowIfNull(state);
			_state = state;
			BuildUI();

			_textName.Text = _state.Name;
			_textName.TextChanged += (_, _) =>
			{
				if (_updating)
					return;
				_state.Name = _textName.Text ?? string.Empty;
			};

			foreach (var ancestry in _state.Data.Ancestries)
				_comboAncestry.Widgets.Add(new Label { Text = $"Ancestry: {ancestry.Name}" });

			_comboAncestry.SelectedIndexChanged += (_, _) =>
			{
				if (_updating)
					return;
				var index = _comboAncestry.SelectedIndex;
				if (index is >= 0 && index is int ancestryIndex && ancestryIndex < _state.Data.Ancestries.Count)
				{
					_state.SelectAncestry(_state.Data.Ancestries[ancestryIndex]);
					Refresh();
				}
			};

			_comboHeritage.SelectedIndexChanged += (_, _) =>
			{
				if (_updating)
					return;
				var index = _comboHeritage.SelectedIndex;
				var heritages = _state.AvailableHeritages;
				if (index is >= 0 && index is int heritageIndex && heritageIndex < heritages.Count)
				{
					_state.SelectHeritage(heritages[heritageIndex]);
					Refresh();
				}
			};

			Refresh();
		}

		public void Refresh()
		{
			_updating = true;
			try
			{
				_textName.Text = _state.Name;
				_comboAncestry.SelectedIndex = _state.Data.Ancestries.ToList().IndexOf(_state.Ancestry);

				var heritages = _state.AvailableHeritages;
				_comboHeritage.Widgets.Clear();
				foreach (var heritage in heritages)
					_comboHeritage.Widgets.Add(new Label { Text = $"Heritage: {heritage.Name}" });
				_comboHeritage.SelectedIndex = heritages.ToList().IndexOf(_state.Heritage);

				var ancestry = _state.Ancestry;
				var currentHeritage = _state.Heritage;
				_labelStats.Text =
					$"HP: {ancestry.HitPoints} | Speed: {ancestry.Speed} ft | Size: {ancestry.Size} | Traits: {string.Join(", ", ancestry.Traits)}";
				_labelAncestryAbilities.Text = BuildAbilityPointsText(ancestry);
				_labelDetails.Text = $"{ancestry.Description}\nHeritage: {currentHeritage.Name} — {currentHeritage.Description}";
			}
			finally
			{
				_updating = false;
			}
		}

		private static string BuildAbilityPointsText(AncestryDefinition ancestry)
		{
			var parts = new List<string>();
			if (ancestry.AbilityBoosts.Length > 0)
				parts.Add($"Boosts: {FormatAbilities(ancestry.AbilityBoosts, "+2")}");
			if (ancestry.AbilityFlaws.Length > 0)
				parts.Add($"Flaws: {FormatAbilities(ancestry.AbilityFlaws, "-2")}");
			if (ancestry.FreeAbilityBoosts > 0)
				parts.Add($"Free ability points: +{ancestry.FreeAbilityBoosts}");

			return string.Join(" | ", parts);
		}

		private static string FormatAbilities(Ability[] abilities, string sign)
		{
			return string.Join(", ", abilities.Select(ability => $"{sign} {ability}"));
		}
	}
}
