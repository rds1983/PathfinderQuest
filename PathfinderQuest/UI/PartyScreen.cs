using System;
using System.Linq;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class PartyScreen
	{
		private readonly Party _party;
		private PathfinderCharacter _selected;

		public event Action CloseRequested;
		public event Action PartyChanged;

		public PartyScreen(Party party)
		{
			ArgumentNullException.ThrowIfNull(party);
			_party = party;
			BuildUI();

			_buttonMoveUp.Click += (_, _) => MoveSelected(-1);
			_buttonMoveDown.Click += (_, _) => MoveSelected(1);
			_buttonDismiss.Click += (_, _) => DismissSelected();
			_buttonClose.Click += (_, _) => CloseRequested?.Invoke();

			_selected = _party.Members.Count > 0 ? _party.Members[0] : null;
			Refresh();
		}

		private void Refresh()
		{
			if (_party.Members.Count == 0)
			{
				_panelRoster.Widgets.Clear();
				_labelTitle.Text = "Party (0/0)";
				_labelName.Text = string.Empty;
				_labelSummary.Text = string.Empty;
				_labelVitals.Text = string.Empty;
				_labelAbilities.Text = string.Empty;
				_labelSkills.Text = string.Empty;
				_labelFeats.Text = string.Empty;
				_buttonMoveUp.Enabled = false;
				_buttonMoveDown.Enabled = false;
				_buttonDismiss.Enabled = false;
				return;
			}

			if (_selected is null || !_party.Members.Contains(_selected))
				_selected = _party.Members[0];

			_labelTitle.Text = $"Party ({_party.Members.Count}/{_party.MaxSize})";
			RebuildRoster();

			var selectedIndex = IndexOfMember(_selected);
			var isHero = selectedIndex == 0;
			_buttonMoveUp.Enabled = !isHero && selectedIndex > 1;
			_buttonMoveDown.Enabled = !isHero && selectedIndex < _party.Members.Count - 1;
			_buttonDismiss.Enabled = !isHero;

			ShowDetails(_selected);
		}

		private void RebuildRoster()
		{
			_panelRoster.Widgets.Clear();
			for (var i = 0; i < _party.MaxSize; i++)
			{
				var slot = i + 1;
				var hasMember = i < _party.Members.Count;
				Button button;

				if (hasMember)
				{
					var member = _party.Members[i];
					var isSelected = ReferenceEquals(member, _selected);
					button = new Button
					{
						Width = 520,
						Content = new Label
						{
							Text = $"{(isSelected ? "> " : "  ")}{slot}. {member.Name} — {member.Ancestry.Name} {member.Class.Name}"
						}
					};
					button.Click += (_, _) =>
					{
						_selected = member;
						_labelStatus.Text = string.Empty;
						Refresh();
					};
				}
				else
				{
					button = new Button
					{
						Width = 520,
						Enabled = false,
						Content = new Label { Text = $"  {slot}. Empty" }
					};
				}

				_panelRoster.Widgets.Add(button);
			}
		}

		private void ShowDetails(PathfinderCharacter character)
		{
			_labelName.Text =
				$"{character.Name} — Level {character.Level} {character.Ancestry.Name} {character.Heritage.Name} {character.Class.Name}";
			_labelSummary.Text =
				$"Background: {character.Background.Name} | Key ability: {character.KeyAbility}";

			var abilities = string.Join(" | ", Enum.GetValues<Ability>().Select(ability =>
			{
				var modifier = character.AbilityScores.GetModifier(ability);
				return $"{ability}: {character.AbilityScores[ability]} ({FormatBonus(modifier)})";
			}));
			_labelAbilities.Text = $"Abilities: {abilities}";

			_labelVitals.Text =
				$"HP: {character.MaxHitPoints} | AC: {character.ArmorClass} | Perception: {FormatBonus(character.Perception)}\n" +
				$"Fortitude: {FormatBonus(character.Fortitude)} | Reflex: {FormatBonus(character.Reflex)} | Will: {FormatBonus(character.Will)}";

			var trainedSkills = character.SkillProficiencies
				.Where(pair => pair.Value != ProficiencyRank.Untrained)
				.OrderBy(pair => pair.Key)
				.Select(pair => $"{pair.Key} {FormatBonus(character.GetSkillBonus(pair.Key))}")
				.ToArray();
			_labelSkills.Text = $"Trained skills: {(trainedSkills.Length == 0 ? "None" : string.Join(", ", trainedSkills))}";

			var feats = character.Feats.Select(feat => feat.Name).ToArray();
			_labelFeats.Text = $"Feats: {(feats.Length == 0 ? "None" : string.Join(", ", feats))}";
		}

		private void MoveSelected(int offset)
		{
			var companionId = GetSelectedCompanionId();
			if (companionId is null)
				return;

			if (_party.TryMoveCompanion(companionId, offset))
			{
				_labelStatus.Text = string.Empty;
				Refresh();
				PartyChanged?.Invoke();
			}
		}

		private void DismissSelected()
		{
			var companionId = GetSelectedCompanionId();
			if (companionId is null)
				return;

			var name = _selected.Name;
			if (_party.TryRemoveCompanion(companionId))
			{
				_selected = _party.Members[0];
				Refresh();
				_labelStatus.Text = $"{name} has left the party.";
				PartyChanged?.Invoke();
			}
		}

		private string GetSelectedCompanionId()
		{
			var index = IndexOfMember(_selected);
			if (index <= 0 || index - 1 >= _party.CompanionIds.Count)
				return null;

			return _party.CompanionIds[index - 1];
		}

		private int IndexOfMember(PathfinderCharacter character)
		{
			for (var i = 0; i < _party.Members.Count; i++)
			{
				if (ReferenceEquals(_party.Members[i], character))
					return i;
			}

			return -1;
		}

		private static string FormatBonus(int value)
		{
			return value >= 0 ? $"+{value}" : value.ToString();
		}
	}
}
