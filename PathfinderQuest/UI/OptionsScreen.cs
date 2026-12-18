using System;

namespace PathfinderQuest.UI
{
	public partial class OptionsScreen
	{
		public event Action BackSelected;

		public OptionsScreen()
		{
			BuildUI();

			_buttonBack.Click += (_, _) => BackSelected?.Invoke();
		}
	}
}
