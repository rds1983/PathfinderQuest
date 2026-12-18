using System;
using System.Linq;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class CharacterClassStep
	{
		private readonly CharacterCreationState _state;
		private bool _updating;

		public CharacterClassStep(CharacterCreationState state)
		{
			ArgumentNullException.ThrowIfNull(state);
			_state = state;
			BuildUI();

			foreach (var background in _state.Data.Backgrounds)
				_comboBackground.Widgets.Add(new Label { Text = $"Background: {background.Name}" });
			foreach (var characterClass in _state.Data.Classes)
				_comboClass.Widgets.Add(new Label { Text = $"Class: {characterClass.Name}" });

			_comboBackground.SelectedIndexChanged += (_, _) =>
			{
				if (_updating)
					return;
				var index = _comboBackground.SelectedIndex;
				if (index is >= 0 && index is int backgroundIndex && backgroundIndex < _state.Data.Backgrounds.Count)
				{
					_state.SelectBackground(_state.Data.Backgrounds[backgroundIndex]);
					Refresh();
				}
			};

			_comboClass.SelectedIndexChanged += (_, _) =>
			{
				if (_updating)
					return;
				var index = _comboClass.SelectedIndex;
				if (index is >= 0 && index is int classIndex && classIndex < _state.Data.Classes.Count)
				{
					_state.SelectClass(_state.Data.Classes[classIndex]);
					Refresh();
				}
			};

			_comboKeyAbility.SelectedIndexChanged += (_, _) =>
			{
				if (_updating)
					return;
				var index = _comboKeyAbility.SelectedIndex;
				if (index is >= 0 && index is int abilityIndex && abilityIndex < _state.Class.KeyAbilities.Length)
				{
					_state.SelectKeyAbility(_state.Class.KeyAbilities[abilityIndex]);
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
				_comboBackground.SelectedIndex = _state.Data.Backgrounds.ToList().IndexOf(_state.Background);
				_comboClass.SelectedIndex = _state.Data.Classes.ToList().IndexOf(_state.Class);

				_comboKeyAbility.Widgets.Clear();
				foreach (var ability in _state.Class.KeyAbilities)
					_comboKeyAbility.Widgets.Add(new Label { Text = $"Key ability: {ability}" });
				_comboKeyAbility.SelectedIndex = Array.IndexOf(_state.Class.KeyAbilities, _state.KeyAbility);

				var background = _state.Background;
				var characterClass = _state.Class;
				_labelDetails.Text =
					$"{background.Name}: {background.Description}\n" +
					$"{characterClass.Name}: {characterClass.Description}\n" +
					$"HP/level: {characterClass.HitPointsPerLevel} | Key abilities: {string.Join(" / ", characterClass.KeyAbilities)} | " +
					$"Saves: Fort {characterClass.Saves.Fortitude}, Ref {characterClass.Saves.Reflex}, Will {characterClass.Saves.Will} | " +
					$"Class skills: choose {characterClass.TrainedSkillCount}\n" +
					$"Background ability boosts: {string.Join(", ", background.AbilityBoosts.Select(ability => $"+2 {ability}"))} | " +
					$"Background trained skill: {background.TrainedSkill} | " +
					$"Class key ability boost: +2 {_state.KeyAbility}";
			}
			finally
			{
				_updating = false;
			}
		}
	}
}
