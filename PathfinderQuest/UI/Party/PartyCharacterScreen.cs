using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class PartyCharacterScreen
	{
		private readonly PathfinderCharacter _character;
		private readonly Action _onClose;

		public PartyCharacterScreen(PathfinderCharacter character, Action onClose)
		{
			ArgumentNullException.ThrowIfNull(character);
			ArgumentNullException.ThrowIfNull(onClose);
			_character = character;
			_onClose = onClose;
			BuildUI();

			_labelTitle.Text = $"{character.Name} — Character";
			_buttonClose.Click += (_, _) => _onClose();
			RebuildTabs();
		}

		private void RebuildTabs()
		{
			_tabControl.Items.Clear();
			_tabControl.Items.Add(new TabItem { Text = "Overview", Content = BuildOverview() });
			_tabControl.Items.Add(new TabItem { Text = "Attributes", Content = BuildAttributes() });
			_tabControl.Items.Add(new TabItem { Text = "Skills", Content = BuildSkills() });
			_tabControl.Items.Add(new TabItem { Text = "Abilities", Content = BuildAbilities() });
			_tabControl.Items.Add(new TabItem { Text = "Feats", Content = BuildFeats() });
			_tabControl.SelectedIndex = 0;
		}

		private Widget BuildOverview()
		{
			var panel = new VerticalStackPanel { Spacing = 6, Width = 1180 };
			AddSection(panel, "Identity");
			AddRow(panel, "Ancestry", $"{_character.Ancestry.Name} ({_character.Heritage.Name})");
			AddRow(panel, "Class", $"{_character.Class.Name} — Level {_character.Level}");
			AddRow(panel, "Experience", $"{_character.ExperiencePoints} XP");
			var pending = _character.PendingFeatChoices > 0 || _character.PendingAbilityChoices > 0
				? $"{_character.PendingFeatChoices} feat, {_character.PendingAbilityChoices} ability/spell"
				: "None";
			AddRow(panel, "Pending Choices", pending);
			AddRow(panel, "Background", _character.Background.Name);
			AddRow(panel, "Key Ability", _character.KeyAbility.ToString());

			AddSection(panel, "Combat");
			AddRow(panel, "Hit Points", _character.MaxHitPoints.ToString());
			AddRow(panel, "Armor Class", _character.ArmorClass.ToString());
			AddRow(panel, "Perception", FormatBonus(_character.Perception));
			AddRow(panel, "Fortitude", FormatBonus(_character.Fortitude));
			AddRow(panel, "Reflex", FormatBonus(_character.Reflex));
			AddRow(panel, "Will", FormatBonus(_character.Will));
			return panel;
		}

		private Widget BuildAttributes()
		{
			var panel = new VerticalStackPanel { Spacing = 6, Width = 1180 };
			AddSection(panel, "Ability Scores");

			var header = new HorizontalStackPanel { Spacing = 10, Width = 1180 };
			header.Widgets.Add(new Label { Text = "Ability", Width = 300, TextColor = Color.Gray });
			header.Widgets.Add(new Label { Text = "Score", Width = 160, TextColor = Color.Gray });
			header.Widgets.Add(new Label { Text = "Modifier", Width = 180, TextColor = Color.Gray });
			header.Widgets.Add(new Label { Text = "Note", Width = 400, TextColor = Color.Gray });
			panel.Widgets.Add(header);

			foreach (var ability in Enum.GetValues<Ability>())
			{
				var isKey = ability == _character.KeyAbility;
				var row = new HorizontalStackPanel { Spacing = 10, Width = 1180 };
				row.Widgets.Add(new Label
				{
					Text = ability.ToString(),
					Width = 300,
					TextColor = isKey ? Color.Gold : Color.White
				});
				row.Widgets.Add(new Label
				{
					Text = _character.AbilityScores[ability].ToString(),
					Width = 160,
					TextColor = isKey ? Color.Gold : Color.White
				});
				row.Widgets.Add(new Label
				{
					Text = FormatBonus(_character.AbilityScores.GetModifier(ability)),
					Width = 180,
					TextColor = isKey ? Color.Gold : Color.White
				});
				row.Widgets.Add(new Label
				{
					Text = isKey ? "Class key ability" : string.Empty,
					Width = 400,
					TextColor = Color.LightGreen
				});
				panel.Widgets.Add(row);
			}

			return panel;
		}

		private Widget BuildSkills()
		{
			var root = new VerticalStackPanel { Spacing = 6, Width = 1180 };
			AddSection(root, "Skills");

			var columns = new HorizontalStackPanel { Spacing = 24, Width = 1180 };
			var left = new VerticalStackPanel { Spacing = 4, Width = 578 };
			var right = new VerticalStackPanel { Spacing = 4, Width = 578 };
			var skills = Enum.GetValues<Skill>().ToArray();
			for (var i = 0; i < skills.Length; i++)
			{
				var skill = skills[i];
				var rank = _character.GetSkillProficiency(skill);
				var trained = rank != ProficiencyRank.Untrained;
				var row = new HorizontalStackPanel { Spacing = 6, Width = 578 };
				row.Widgets.Add(new Label
				{
					Text = skill.ToString(),
					Width = 300,
					TextColor = trained ? Color.White : Color.Gray
				});
				row.Widgets.Add(new Label
				{
					Text = rank.ToString(),
					Width = 170,
					TextColor = trained ? Color.LightGreen : Color.Gray
				});
				row.Widgets.Add(new Label
				{
					Text = FormatBonus(_character.GetSkillBonus(skill)),
					Width = 90,
					HorizontalAlignment = HorizontalAlignment.Right,
					TextColor = trained ? Color.Gold : Color.Gray
				});
				if (i < 9)
					left.Widgets.Add(row);
				else
					right.Widgets.Add(row);
			}

			columns.Widgets.Add(left);
			columns.Widgets.Add(right);
			root.Widgets.Add(columns);
			return root;
		}

		private Widget BuildAbilities()
		{
			var panel = new VerticalStackPanel { Spacing = 8, Width = 1180 };
			AddSection(panel, "Abilities & Spells");
			foreach (var ability in _character.Abilities.OrderBy(ability => ability.Name, StringComparer.Ordinal))
			{
				panel.Widgets.Add(new Label
				{
					Text = $"{ability.Name} — {ability.Kind} ({ability.ActionCost} action{(ability.ActionCost == 1 ? "" : "s")})",
					TextColor = Color.Gold
				});
				panel.Widgets.Add(new Label
				{
					Text = ability.Description,
					Wrap = true,
					Width = 1180,
					TextColor = Color.LightGray
				});
			}

			return panel;
		}

		private Widget BuildFeats()
		{
			var panel = new VerticalStackPanel { Spacing = 8, Width = 1180 };
			AddSection(panel, "Feats");
			if (_character.Feats.Count == 0)
			{
				panel.Widgets.Add(new Label { Text = "(none)", TextColor = Color.Gray });
				return panel;
			}

			foreach (var feat in _character.Feats)
			{
				panel.Widgets.Add(new Label
				{
					Text = $"{feat.Name} ({feat.Category})",
					TextColor = Color.Gold
				});
				panel.Widgets.Add(new Label
				{
					Text = feat.Description,
					Wrap = true,
					Width = 1180,
					TextColor = Color.LightGray
				});
			}

			return panel;
		}

		private static void AddSection(VerticalStackPanel panel, string title)
		{
			panel.Widgets.Add(new Label
			{
				Text = title,
				TextColor = Color.Gold
			});
		}

		private static void AddRow(VerticalStackPanel panel, string label, string value)
		{
			var row = new HorizontalStackPanel { Spacing = 12, Width = 1180 };
			row.Widgets.Add(new Label
			{
				Text = label,
				Width = 260,
				TextColor = Color.LightGray
			});
			row.Widgets.Add(new Label
			{
				Text = value,
				Wrap = true,
				Width = 900
			});
			panel.Widgets.Add(row);
		}

		private static string FormatBonus(int value)
		{
			return value >= 0 ? $"+{value}" : value.ToString();
		}
	}
}
