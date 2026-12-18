using System;

namespace PathfinderQuest.UI
{
	public partial class InnScreen
	{
		public event Action RestRequested;
		public event Action LeaveRequested;

		public InnScreen(string title, string greeting)
		{
			BuildUI();

			_labelTitle.Text = title;
			_labelGreeting.Text = greeting;
			_buttonRest.Click += (_, _) => RestRequested?.Invoke();
			_buttonLeave.Click += (_, _) => LeaveRequested?.Invoke();
		}
	}
}
