namespace PathfinderQuest.UI
{
	public partial class InnScreen
	{
		private readonly string _innName;

		public InnScreen(string title, string greeting)
		{
			BuildUI();

			_innName = title;
			_labelTitle.Text = title;
			_labelGreeting.Text = greeting;
			_buttonRest.Click += (_, _) => PQ.GameView.RestAtInn(_innName);
			_buttonLeave.Click += (_, _) => PQ.GameView.CloseOverlay();
		}
	}
}
