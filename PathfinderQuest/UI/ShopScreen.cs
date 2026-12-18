using System;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class ShopScreen
	{
		public event Action LeaveRequested;

		public ShopScreen(ShopDefinition shop)
		{
			ArgumentNullException.ThrowIfNull(shop);
			BuildUI();

			_labelTitle.Text = shop.Name;
			_labelGreeting.Text = shop.Greeting;
			_labelHint.Text = "Purchasing will be available once the inventory system is in place.";

			foreach (var ware in shop.Wares)
			{
				var row = new VerticalStackPanel { Spacing = 2, Width = 1180 };
				row.Widgets.Add(new Label
				{
					Text = $"{ware.Name} — {ware.Price} sp",
					TextColor = Color.Gold
				});
				row.Widgets.Add(new Label
				{
					Text = ware.Description,
					Wrap = true,
					Width = 1180
				});
				_panelWares.Widgets.Add(row);
			}

			_buttonLeave.Click += (_, _) => LeaveRequested?.Invoke();
		}
	}
}
