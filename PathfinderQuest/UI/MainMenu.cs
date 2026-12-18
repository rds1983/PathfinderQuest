using System;

namespace PathfinderQuest.UI
{
	public partial class MainMenu
	{
		public event Action StartNewGameSelected;
		public event Action OptionsSelected;
		public event Action QuitSelected;

		public MainMenu()
		{
			BuildUI();

			_menuItemStartNewGame.Selected += (_, _) => StartNewGameSelected?.Invoke();
			_menuItemOptions.Selected += (_, _) => OptionsSelected?.Invoke();
			_menuItemQuit.Selected += (_, _) => QuitSelected?.Invoke();
		}
	}
}
