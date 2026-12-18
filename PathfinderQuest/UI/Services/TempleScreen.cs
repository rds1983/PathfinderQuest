namespace PathfinderQuest.UI
{
	public partial class TempleScreen
	{
		private readonly string _templeName;

		public TempleScreen(string title, string greeting)
		{
			BuildUI();

			_templeName = title;
			_labelTitle.Text = title;
			_labelGreeting.Text = greeting;
			_buttonBless.Click += (_, _) => PQ.GameView.ReceiveBlessing(_templeName);
			_buttonLeave.Click += (_, _) => PQ.GameView.CloseOverlay();
		}
	}
}
