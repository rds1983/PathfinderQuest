using System;
using System.Linq;
using Myra.Graphics2D.UI;
using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class CharacterCreationScreen
	{
		private static readonly string[] StepTitles =
		{
			"Step 1 of 5: Ancestry & Heritage",
			"Step 2 of 5: Background & Class",
			"Step 3 of 5: Ability Boosts",
			"Step 4 of 5: Skills",
			"Step 5 of 5: Review"
		};

		private readonly CharacterCreationState _state;
		private readonly CharacterAncestryStep _ancestryStep;
		private readonly CharacterClassStep _classStep;
		private readonly CharacterBoostsStep _boostsStep;
		private readonly CharacterSkillsStep _skillsStep;
		private readonly CharacterReviewStep _reviewStep;
		private int _stepIndex;

		public CharacterCreationScreen() : this(new CharacterCreationState(PQ.Data))
		{
		}

		private CharacterCreationScreen(CharacterCreationState state)
		{
			ArgumentNullException.ThrowIfNull(state);
			_state = state;

			BuildUI();

			_ancestryStep = new CharacterAncestryStep(state);
			_classStep = new CharacterClassStep(state);
			_boostsStep = new CharacterBoostsStep(state);
			_skillsStep = new CharacterSkillsStep(state);
			_reviewStep = new CharacterReviewStep(state);

			_buttonBack.Click += (_, _) => OnBack();
			_buttonNext.Click += (_, _) => OnNext();

			ShowStep(0);
		}

		private void ShowStep(int index)
		{
			_stepIndex = index;
			_labelError.Text = string.Empty;
			_labelTitle.Text = StepTitles[index];
			_labelNextButton.Text = index == StepTitles.Length - 1 ? "Create Hero" : "Next";

			_stepHost.Widgets.Clear();
			switch (index)
			{
				case 0:
					_stepHost.Widgets.Add(_ancestryStep);
					_ancestryStep.Refresh();
					break;
				case 1:
					_stepHost.Widgets.Add(_classStep);
					_classStep.Refresh();
					break;
				case 2:
					_stepHost.Widgets.Add(_boostsStep);
					_boostsStep.Refresh();
					break;
				case 3:
					_stepHost.Widgets.Add(_skillsStep);
					_skillsStep.Refresh();
					break;
				case 4:
					_stepHost.Widgets.Add(_reviewStep);
					_reviewStep.Refresh();
					break;
			}
		}

		private void OnBack()
		{
			if (_stepIndex == 0)
			{
				PQ.ShowScreen(new SaveSelectScreen());
				return;
			}

			ShowStep(_stepIndex - 1);
		}

		private void OnNext()
		{
			switch (_stepIndex)
			{
				case 0:
					if (string.IsNullOrWhiteSpace(_state.Name))
					{
						_labelError.Text = "Please enter a hero name.";
						return;
					}
					ShowStep(1);
					break;
				case 1:
					ShowStep(2);
					break;
				case 2:
					var abilityErrors = _state.Validate()
						.Where(error => !error.Contains("skill", StringComparison.OrdinalIgnoreCase) &&
							!error.Contains("Name is required", StringComparison.OrdinalIgnoreCase))
						.ToArray();
					if (abilityErrors.Length > 0)
					{
						_labelError.Text = string.Join(" ", abilityErrors);
						return;
					}
					ShowStep(3);
					break;
				case 3:
					var skillErrors = _state.Validate();
					if (skillErrors.Count > 0)
					{
						_labelError.Text = string.Join(" ", skillErrors);
						return;
					}
					ShowStep(4);
					break;
				case 4:
					var errors = _state.Validate();
					if (errors.Count > 0)
					{
						_labelError.Text = string.Join(" ", errors);
						return;
					}

					var character = _state.CreateCharacter();
					PQ.ShowSaveNameDialog("Name Your Save", character.Name, saveName =>
					{
						var snapshot = new SaveData
						{
							Character = character,
							Gold = PQ.Data.Settings.StartingGold
						};
						try
						{
							PQ.Saves.Save(saveName, snapshot);
						}
						catch (Exception ex)
						{
							PQ.LogError(ex, "Failed to create save '{0}'", saveName);
							return;
						}

						PQ.LogInfo(
							"Created hero '{0}': {1} {2} {3}, level {4}, HP {5}, AC {6}",
							character.Name,
							character.Ancestry.Name,
							character.Heritage.Name,
							character.Class.Name,
							character.Level,
							character.MaxHitPoints,
							character.ArmorClass);
						PQ.StartSession(saveName, snapshot);
					});
					break;
			}
		}
	}
}
