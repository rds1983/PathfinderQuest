using System;
using System.Collections.Generic;
using System.Linq;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class CharacterSkillsStep
	{
		private readonly CharacterCreationState _state;
		private bool _updating;

		public CharacterSkillsStep(CharacterCreationState state)
		{
			ArgumentNullException.ThrowIfNull(state);
			_state = state;
			BuildUI();
			_labelSkillDescription.Text = "Hover over a skill to see its description.";
			Refresh();
		}

		public void Refresh()
		{
			_updating = true;
			try
			{
				var feat = _state.Data.Feats.FirstOrDefault(f => f.Id == _state.Background.SkillFeatId);
				_labelBackgroundSkill.Text =
					$"{_state.Background.TrainedSkill} (trained) | Background feat: {feat?.Name ?? _state.Background.SkillFeatId}";

				RebuildSkills();

				var scores = _state.PreviewAbilityScores();
				var lines = new List<string>
				{
					string.Join(" | ", Enum.GetValues<Ability>().Select(ability =>
					{
						var modifier = scores.GetModifier(ability);
						return $"{ability} {scores[ability]} ({(modifier >= 0 ? $"+{modifier}" : modifier.ToString())})";
					})),
					$"HP: {_state.PreviewMaxHitPoints} | AC: {_state.PreviewArmorClass} | Fortitude: {_state.PreviewFortitude} | Reflex: {_state.PreviewReflex} | Will: {_state.PreviewWill} | Perception: {_state.PreviewPerception}",
					$"Trained skills: {_state.TrainedSkills.Count}/{_state.Class.TrainedSkillCount} selected"
				};
				_labelPreview.Text = string.Join("\n", lines);
			}
			finally
			{
				_updating = false;
			}
		}

		private void RebuildSkills()
		{
			_panelSkills.Widgets.Clear();
			var skills = _state.Class.ClassSkills.Where(skill => skill != _state.Background.TrainedSkill).ToArray();
			var selectedCount = _state.TrainedSkills.Count;
			var maxCount = _state.Class.TrainedSkillCount;
			HorizontalStackPanel row = null;

			for (var i = 0; i < skills.Length; i++)
			{
				if (i % 3 == 0)
				{
					row = new HorizontalStackPanel { Spacing = 12 };
					_panelSkills.Widgets.Add(row);
				}

				var skill = skills[i];
				var isChecked = _state.IsTrainedSkillSelected(skill);
				var check = new CheckButton
				{
					IsChecked = isChecked,
					Enabled = isChecked || selectedCount < maxCount,
					Width = 450,
					Content = new Label { Text = skill.ToString() }
				};
				check.MouseEntered += (_, _) =>
				{
					_labelSkillDescription.Text = $"{skill}: {_state.GetSkillDescription(skill)}";
				};
				check.IsCheckedChanged += (_, _) =>
				{
					if (_updating)
						return;
					_state.SetTrainedSkill(skill, check.IsChecked);
					Refresh();
				};
				row.Widgets.Add(check);
			}
		}
	}
}
