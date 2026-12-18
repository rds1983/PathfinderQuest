namespace PathfinderQuest.UI
{
	public partial class OptionsScreen
	{
		public OptionsScreen()
		{
			BuildUI();

			_buttonBack.Click += (_, _) => PQ.ShowScreen(new MainMenu());
		}
	}
}
