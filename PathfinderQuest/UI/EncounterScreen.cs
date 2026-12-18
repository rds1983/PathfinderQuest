using System;
using System.Linq;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class EncounterScreen
	{
		public event Action ContinueRequested;

		public EncounterScreen(EncounterDefinition encounter, string introMessage)
		{
			ArgumentNullException.ThrowIfNull(encounter);
			BuildUI();

			_labelTitle.Text = encounter.Name;
			var description = encounter.Description;
			if (!string.IsNullOrWhiteSpace(introMessage))
				description = $"{introMessage}\n\n{description}";
			_labelDescription.Text = description;

			var enemies = encounter.Enemies.Select(enemy =>
				enemy.Count > 1 ? $"{enemy.Count}x {enemy.Name}" : enemy.Name);
			_labelEnemies.Text = $"Enemies: {string.Join(", ", enemies)}";

			_buttonContinue.Click += (_, _) => ContinueRequested?.Invoke();
		}
	}
}
