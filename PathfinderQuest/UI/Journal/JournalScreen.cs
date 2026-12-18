using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class JournalScreen
	{
		public JournalScreen()
		{
			BuildUI();

			_labelTitle.Text = "Journal";
			_buttonClose.Click += (_, _) => PQ.GameView.CloseOverlay();
			Refresh();
		}

		private void Refresh()
		{
			_panelQuests.Widgets.Clear();
			var log = PQ.QuestLog;
			if (log is null)
			{
				AddEmpty("No active quests.");
				return;
			}

			if (log.ActiveQuests.Count > 0)
			{
				AddSectionHeader("Active Quests");
				foreach (var quest in log.ActiveQuests)
					AddQuestBlock(quest, log.GetCompletedObjectiveCount(quest), isCompleted: false);
			}
			else
			{
				AddEmpty("No active quests.");
			}

			if (log.CompletedQuests.Count > 0)
			{
				AddSectionHeader("Completed Quests");
				foreach (var quest in log.CompletedQuests)
					AddQuestBlock(quest, quest.Objectives.Length, isCompleted: true);
			}
		}

		private void AddSectionHeader(string text)
		{
			_panelQuests.Widgets.Add(new Label
			{
				Text = text,
				TextColor = Color.Gold
			});
		}

		private void AddEmpty(string text)
		{
			_panelQuests.Widgets.Add(new Label
			{
				Text = text,
				TextColor = Color.Gray
			});
		}

		private void AddQuestBlock(QuestDefinition quest, int completedObjectiveCount, bool isCompleted)
		{
			var block = new VerticalStackPanel { Spacing = 3, Width = 1180 };
			block.Widgets.Add(new Label
			{
				Text = isCompleted ? $"{quest.Name} (Complete)" : quest.Name,
				TextColor = isCompleted ? new Color(130, 190, 130) : Color.Gold
			});
			block.Widgets.Add(new Label
			{
				Text = quest.Description,
				Wrap = true,
				Width = 1180,
				TextColor = Color.LightGray
			});

			for (var i = 0; i < quest.Objectives.Length; i++)
			{
				var objective = quest.Objectives[i];
				var done = i < completedObjectiveCount;
				var current = !isCompleted && i == completedObjectiveCount;
				var prefix = done ? "[x]" : current ? "> [ ]" : "  [ ]";
				var color = done ? new Color(130, 190, 130) : current ? Color.White : Color.Gray;
				block.Widgets.Add(new Label
				{
					Text = $"  {prefix} {objective.Description}",
					Wrap = true,
					Width = 1140,
					TextColor = color
				});
			}

			_panelQuests.Widgets.Add(block);
		}
	}
}
