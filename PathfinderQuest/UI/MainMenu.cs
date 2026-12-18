namespace PathfinderQuest.UI
{
	public partial class MainMenu
	{
		public MainMenu()
		{
			BuildUI();

			_menuItemPlay.Selected += (_, _) => PQ.ShowScreen(new SlotSelectScreen());
			_menuItemOptions.Selected += (_, _) => PQ.ShowScreen(new OptionsScreen());
			_menuItemQuit.Selected += (_, _) => PQ.Exit();
		}
	}
}
