using System;
using System.Linq;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class CharacterReviewStep
	{
		private readonly CharacterCreationState _state;

		public CharacterReviewStep(CharacterCreationState state)
		{
			ArgumentNullException.ThrowIfNull(state);
			_state = state;
			BuildUI();
			Refresh();
		}

		public void Refresh()
		{
			var ancestry = _state.Ancestry;
			var heritage = _state.Heritage;
			var background = _state.Background;
			var characterClass = _state.Class;
			var feat = _state.Data.Feats.FirstOrDefault(f => f.Id == background.SkillFeatId);
			var scores = _state.PreviewAbilityScores();

			var spentBoosts = string.Join(", ", _state.AbilityBoosts
				.Where(pair => pair.Value > 0)
				.OrderBy(pair => pair.Key)
				.Select(pair => $"{pair.Key} +{pair.Value * AbilityScores.BoostAmount}"));
			var spentText = string.IsNullOrEmpty(spentBoosts) ? string.Empty : $" — {spentBoosts}";
			var spentCount = _state.AbilityBoosts.Values.Sum();

			_labelSummary.Text =
				$"Name: {_state.Name}\n" +
				$"Ancestry: {ancestry.Name} | Heritage: {heritage.Name}\n" +
				$"Background: {background.Name} (trained skill: {background.TrainedSkill}, feat: {feat?.Name ?? background.SkillFeatId})\n" +
				$"Class: {characterClass.Name} | Key ability: {_state.KeyAbility}\n" +
				$"Ability points spent: {spentCount}/{_state.TotalAbilityBoostPoints}{spentText}";

			var trainedSkills = new[] { background.TrainedSkill }
				.Concat(_state.TrainedSkills.OrderBy(skill => skill))
				.Select(skill => skill.ToString());
			var abilityLines = string.Join("\n", Enum.GetValues<Ability>().Select(ability =>
			{
				var modifier = scores.GetModifier(ability);
				return $"{ability}: {scores[ability]} ({(modifier >= 0 ? $"+{modifier}" : modifier.ToString())})";
			}));

			_labelDetails.Text =
				abilityLines + "\n" +
				$"HP: {_state.PreviewMaxHitPoints} | AC: {_state.PreviewArmorClass} | Fortitude: {_state.PreviewFortitude} | Reflex: {_state.PreviewReflex} | Will: {_state.PreviewWill} | Perception: {_state.PreviewPerception}\n" +
				$"Trained skills: {string.Join(", ", trainedSkills)}";
		}
	}
}
