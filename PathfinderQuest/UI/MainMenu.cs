using System;

namespace PathfinderQuest.UI
{
	public partial class MainMenu
	{
		public event Action PlaySelected;
		public event Action OptionsSelected;
		public event Action QuitSelected;

		public MainMenu()
		{
			BuildUI();

			_menuItemPlay.Selected += (_, _) => PlaySelected?.Invoke();
			_menuItemOptions.Selected += (_, _) => OptionsSelected?.Invoke();
			_menuItemQuit.Selected += (_, _) => QuitSelected?.Invoke();
		}
	}
}
