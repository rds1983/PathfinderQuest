using PathfinderQuest.Data;

namespace PathfinderQuest.UI
{
	public partial class MainMenu
	{
		public MainMenu()
		{
			BuildUI();

			_menuItemNewGame.Selected += (_, _) => PQ.ShowScreen(new CharacterCreationScreen());
			_menuItemLoad.Selected += (_, _) =>
			{
				if (_menuItemLoad.Enabled)
					PQ.ShowScreen(new SaveSelectScreen());
			};
			_menuItemOptions.Selected += (_, _) => PQ.ShowScreen(new OptionsScreen());
			_menuItemQuit.Selected += (_, _) => PQ.Exit();

			_menuItemLoad.Enabled = HasAnySaves(PQ.Saves);
		}

		public static bool HasAnySaves(SaveStore saves)
		{
			return saves is not null && saves.ListSaveNames().Count > 0;
		}
	}
}
