using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class LevelUpScreen
	{
		private readonly List<PathfinderCharacter> _members;
		private int _index;

		private PathfinderCharacter Current => _index >= 0 && _index < _members.Count ? _members[_index] : null;

		public LevelUpScreen()
		{
			_members = PQ.Party.Members
				.Where(member => member.PendingFeatChoices > 0 || member.PendingAbilityChoices > 0)
				.ToList();
			BuildUI();

			_buttonContinue.Click += (_, _) => AdvanceOrFinish();
			Refresh();
		}

		private void Refresh()
		{
			var character = Current;
			if (character is null)
			{
				CloseScreen();
				return;
			}

			_labelTitle.Text = $"Level Up — {character.Name} (Level {character.Level})";
			_labelSummary.Text = $"Experience: {character.ExperiencePoints} XP | Pending choices: {character.PendingFeatChoices} feat(s), {character.PendingAbilityChoices} ability/spell(s)";
			_labelFeats.Text = "Feats";
			_labelAbilities.Text = "Abilities & Spells";
			RebuildFeats(character);
			RebuildAbilities(character);

			var complete = character.PendingFeatChoices == 0 && character.PendingAbilityChoices == 0;
			_buttonContinue.Enabled = complete;
			_buttonContinue.Content = new Label
			{
				Text = complete
					? (_index < _members.Count - 1 ? "Next Hero" : "Finish")
					: "Choose remaining rewards"
			};
		}

		private void RebuildFeats(PathfinderCharacter character)
		{
			_panelFeats.Widgets.Clear();
			foreach (var feat in PQ.Data.Feats.OrderBy(feat => feat.Name, StringComparer.Ordinal))
			{
				var capturedFeat = feat;
				var known = character.Feats.Contains(feat);
				var enabled = !known && character.PendingFeatChoices > 0;
				var nameLabel = new Label
				{
					Text = known ? $"{feat.Name} ({feat.Category}) — known" : $"{feat.Name} ({feat.Category})",
					TextColor = enabled ? Color.Gold : Color.Gray
				};
				var descriptionLabel = new Label
				{
					Text = feat.Description,
					Wrap = true,
					Width = 640,
					TextColor = enabled ? Color.LightGray : Color.Gray
				};
				var button = new Button
				{
					Width = 670,
					Enabled = enabled,
					Content = new VerticalStackPanel
					{
						Spacing = 2,
						Widgets = { nameLabel, descriptionLabel }
					}
				};
				if (enabled)
				{
					button.Click += (_, _) =>
					{
						if (!character.TryChooseFeat(capturedFeat))
							return;
						_labelStatus.Text = $"{character.Name} chose feat: {capturedFeat.Name}.";
						PQ.SaveGameState();
						Refresh();
					};
				}
				_panelFeats.Widgets.Add(button);
			}
		}

		private void RebuildAbilities(PathfinderCharacter character)
		{
			_panelAbilities.Widgets.Clear();
			foreach (var ability in PQ.Data.Abilities
				.Where(ability => ability.Kind != CombatAbilityKind.Consumable)
				.OrderBy(ability => ability.Name, StringComparer.Ordinal))
			{
				var capturedAbility = ability;
				var known = character.Abilities.Contains(ability);
				var enabled = !known && character.PendingAbilityChoices > 0;
				var nameLabel = new Label
				{
					Text = known
						? $"{ability.Name} — {ability.Kind} ({ability.ActionCost} action{(ability.ActionCost == 1 ? "" : "s")}) — known"
						: $"{ability.Name} — {ability.Kind} ({ability.ActionCost} action{(ability.ActionCost == 1 ? "" : "s")})",
					TextColor = enabled ? Color.Gold : Color.Gray
				};
				var descriptionLabel = new Label
				{
					Text = ability.Description,
					Wrap = true,
					Width = 640,
					TextColor = enabled ? Color.LightGray : Color.Gray
				};
				var button = new Button
				{
					Width = 670,
					Enabled = enabled,
					Content = new VerticalStackPanel
					{
						Spacing = 2,
						Widgets = { nameLabel, descriptionLabel }
					}
				};
				if (enabled)
				{
					button.Click += (_, _) =>
					{
						if (!character.TryChooseAbility(capturedAbility))
							return;
						_labelStatus.Text = $"{character.Name} learned: {capturedAbility.Name}.";
						PQ.SaveGameState();
						Refresh();
					};
				}
				_panelAbilities.Widgets.Add(button);
			}
		}

		private void AdvanceOrFinish()
		{
			var character = Current;
			if (character is null)
			{
				CloseScreen();
				return;
			}
			if (character.PendingFeatChoices > 0 || character.PendingAbilityChoices > 0)
				return;

			_index++;
			if (_index >= _members.Count)
			{
				CloseScreen();
				return;
			}

			_labelStatus.Text = $"{character.Name}'s choices saved.";
			Refresh();
		}

		private void CloseScreen()
		{
			PQ.SaveGameState();
			PQ.GameView.CloseOverlay();
		}
	}
}
