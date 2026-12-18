using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class ShopScreen
	{
		private readonly ShopDefinition _shop;
		private readonly List<ItemEntry> _traderStock = new();
		private readonly List<ItemEntry> _sellEntries = new();
		private readonly List<ItemEntry> _buyEntries = new();

		private Panel _quantityPrompt;
		private ItemDefinition _promptItem;
		private bool _promptIsSell;
		private int _promptMax;
		private int _promptAmount;
		private Label _promptAmountLabel;
		private Label _promptTotalLabel;
		private Button _promptMinus;
		private Button _promptPlus;

		public ShopScreen(ShopDefinition shop)
		{
			ArgumentNullException.ThrowIfNull(shop);
			_shop = shop;
			foreach (var ware in shop.Wares)
				AddTraderStock(ware, 1);
			BuildUI();

			_labelTitle.Text = _shop.Name;
			_labelGreeting.Text = shop.Greeting;
			_labelPlayer.Text = "ITEMS";
			_labelTrader.Text = "TRADER";
			_labelTraderHint.Text = "Buys at half price.";
			_labelDetails.TextColor = Color.LightGray;
			_labelDetails.Text = "Hover an item for details.";
			_buttonTrade.Click += (_, _) => ExecuteTrade();
			_buttonClear.Click += (_, _) =>
			{
				_sellEntries.Clear();
				_buyEntries.Clear();
				_labelStatus.Text = string.Empty;
				Refresh();
			};
			_buttonLeave.Click += (_, _) => PQ.GameView.CloseOverlay();
			Refresh();
		}

		private void Refresh()
		{
			_labelPlayerGold.Text = $"Silver: {PQ.Inventory.Gold} sp";
			_labelDetails.Text = "Hover an item for details.";
			RebuildPlayerItems();
			RebuildTraderItems();
			RefreshSummary();
		}

		private void RebuildPlayerItems()
		{
			_panelPlayerItems.Widgets.Clear();
			if (PQ.Inventory.Items.Count == 0)
			{
				_panelPlayerItems.Widgets.Add(new Label { Text = "(empty)", TextColor = Color.Gray });
				return;
			}

			foreach (var entry in PQ.Inventory.Items.OrderBy(entry => entry.Item.Name))
			{
				var item = entry.Item;
				var selected = GetSelectedCount(_sellEntries, item);
				_panelPlayerItems.Widgets.Add(CreateItemRow(item, entry.Count, item.SellPrice, selected, isSell: true));
			}
		}

		private void RebuildTraderItems()
		{
			_panelTraderItems.Widgets.Clear();
			if (_traderStock.Count == 0)
			{
				_panelTraderItems.Widgets.Add(new Label { Text = "(empty)", TextColor = Color.Gray });
				return;
			}

			foreach (var entry in _traderStock.OrderBy(entry => entry.Item.Name))
			{
				var item = entry.Item;
				var selected = GetSelectedCount(_buyEntries, item);
				_panelTraderItems.Widgets.Add(CreateItemRow(item, entry.Count, item.Price, selected, isSell: false));
			}
		}

		private Widget CreateItemRow(ItemDefinition item, int available, int price, int selected, bool isSell)
		{
			var amountSuffix = available > 1
				? selected > 0
					? $" ({selected}/{available})"
					: $" ({available})"
				: string.Empty;
			var button = new Button
			{
				Width = 600,
				Content = new HorizontalStackPanel
				{
					Spacing = 8,
					Width = 580,
					Widgets =
					{
						new Label
						{
							Text = $"{(selected > 0 ? "> " : "  ")}{item.Name}{amountSuffix}",
							Width = 470,
							TextColor = selected > 0 ? Color.Gold : Color.White
						},
						new Label
						{
							Text = $"{price} sp",
							Width = 100,
							HorizontalAlignment = HorizontalAlignment.Right,
							TextColor = selected > 0 ? Color.Gold : Color.LightGray
						}
					}
				}
			};
			button.Click += (_, _) => HandleItemClick(item, isSell, available);
			button.MouseEntered += (_, _) => ShowItemDetails(item);
			button.MouseLeft += (_, _) => ClearItemDetails();
			return button;
		}

		private void ShowItemDetails(ItemDefinition item)
		{
			var parts = new List<string>();
			if (item.ArmorClassBonus > 0)
				parts.Add($"+{item.ArmorClassBonus} AC");
			if (!string.IsNullOrWhiteSpace(item.Damage))
				parts.Add($"Damage: {item.Damage}");
			_labelDetails.Text = parts.Count == 0
				? $"{item.Name} — {item.Description}"
				: $"{item.Name} — {item.Description} | {string.Join(" | ", parts)}";
		}

		private void ClearItemDetails()
		{
			_labelDetails.Text = "Hover an item for details.";
		}

		private void HandleItemClick(ItemDefinition item, bool isSell, int available)
		{
			if (available > 1)
			{
				OpenQuantityPrompt(item, isSell);
				return;
			}

			var selections = isSell ? _sellEntries : _buyEntries;
			var current = GetSelectedCount(selections, item);
			SetSelection(selections, item, current > 0 ? 0 : 1);
			_labelStatus.Text = string.Empty;
			Refresh();
		}

		private void OpenQuantityPrompt(ItemDefinition item, bool isSell)
		{
			var available = isSell ? PQ.Inventory.GetCount(item) : GetTraderCount(item);
			if (available <= 0)
				return;

			CloseQuantityPrompt();
			_promptItem = item;
			_promptIsSell = isSell;
			_promptMax = available;
			var existing = GetSelectedCount(isSell ? _sellEntries : _buyEntries, item);
			_promptAmount = existing > 0 ? System.Math.Min(existing, available) : 1;

			_quantityPrompt = new Panel
			{
				HorizontalAlignment = HorizontalAlignment.Stretch,
				VerticalAlignment = VerticalAlignment.Stretch,
				Background = new SolidBrush("#000000AA")
			};

			var card = new VerticalStackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Width = 640,
				Spacing = 12,
				Padding = new Thickness(24),
				Background = new SolidBrush("#1E2235")
			};
			card.Widgets.Add(new Label
			{
				Text = item.Name,
				HorizontalAlignment = HorizontalAlignment.Center,
				TextColor = Color.Gold
			});
			card.Widgets.Add(new Label
			{
				Text = $"{(isSell ? "Sell" : "Buy")} price: {(isSell ? item.SellPrice : item.Price)} sp | Available: x{available}",
				HorizontalAlignment = HorizontalAlignment.Center,
				Wrap = true,
				Width = 590,
				TextColor = Color.LightGray
			});

			var amountRow = new HorizontalStackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				Spacing = 14
			};
			_promptMinus = new Button { Content = new Label { Text = "-" } };
			_promptMinus.Click += (_, _) => AdjustPromptAmount(-1);
			_promptAmountLabel = new Label
			{
				Width = 80,
				HorizontalAlignment = HorizontalAlignment.Center,
				TextColor = Color.Gold
			};
			_promptPlus = new Button { Content = new Label { Text = "+" } };
			_promptPlus.Click += (_, _) => AdjustPromptAmount(1);
			amountRow.Widgets.Add(_promptMinus);
			amountRow.Widgets.Add(_promptAmountLabel);
			amountRow.Widgets.Add(_promptPlus);
			card.Widgets.Add(amountRow);

			_promptTotalLabel = new Label
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				TextColor = Color.Gold
			};
			card.Widgets.Add(_promptTotalLabel);

			var confirm = new Button { Content = new Label { Text = "Confirm" } };
			confirm.Click += (_, _) => ConfirmQuantityPrompt();
			var cancel = new Button { Content = new Label { Text = "Cancel" } };
			cancel.Click += (_, _) => CloseQuantityPrompt();
			var buttonRow = new HorizontalStackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				Spacing = 16
			};
			buttonRow.Widgets.Add(confirm);
			buttonRow.Widgets.Add(cancel);
			card.Widgets.Add(buttonRow);

			_quantityPrompt.Widgets.Add(card);
			Widgets.Add(_quantityPrompt);
			RefreshPrompt();
		}

		private void AdjustPromptAmount(int delta)
		{
			_promptAmount = System.Math.Clamp(_promptAmount + delta, 0, _promptMax);
			RefreshPrompt();
		}

		private void RefreshPrompt()
		{
			if (_quantityPrompt is null || _promptItem is null)
				return;

			var price = _promptIsSell ? _promptItem.SellPrice : _promptItem.Price;
			_promptAmountLabel.Text = _promptAmount.ToString();
			_promptTotalLabel.Text = _promptIsSell
				? $"You receive: {price * _promptAmount} sp"
				: $"You pay: {price * _promptAmount} sp";
			_promptMinus.Enabled = _promptAmount > 0;
			_promptPlus.Enabled = _promptAmount < _promptMax;
		}

		private void ConfirmQuantityPrompt()
		{
			if (_promptItem is null)
				return;

			var selections = _promptIsSell ? _sellEntries : _buyEntries;
			SetSelection(selections, _promptItem, _promptAmount);
			_labelStatus.Text = string.Empty;
			CloseQuantityPrompt();
			Refresh();
		}

		private void CloseQuantityPrompt()
		{
			if (_quantityPrompt is not null)
				Widgets.Remove(_quantityPrompt);

			_quantityPrompt = null;
			_promptItem = null;
			_promptAmountLabel = null;
			_promptTotalLabel = null;
			_promptMinus = null;
			_promptPlus = null;
		}

		private void RefreshSummary()
		{
			var sellTotal = _sellEntries.Sum(entry => entry.Item.SellPrice * entry.Count);
			var buyTotal = _buyEntries.Sum(entry => entry.Item.Price * entry.Count);
			var net = buyTotal - sellTotal;

			if (_sellEntries.Count == 0 && _buyEntries.Count == 0)
				_labelArrow.Text = "Select items to trade";
			else if (net > 0)
				_labelArrow.Text = $"You pay {net} sp  ==> ";
			else if (net < 0)
				_labelArrow.Text = $"<==  Trader pays {-net} sp";
			else
				_labelArrow.Text = "Even trade (0 sp)";

			_buttonTrade.Enabled = _sellEntries.Count > 0 || _buyEntries.Count > 0;
		}

		private void ExecuteTrade()
		{
			var giveItems = ExpandEntries(_sellEntries);
			var receiveItems = ExpandEntries(_buyEntries);
			if (!PQ.Inventory.TryTrade(giveItems, receiveItems, out var netPayment))
			{
				_labelStatus.Text = netPayment > PQ.Inventory.Gold
					? $"Not enough silver — you need {netPayment - PQ.Inventory.Gold} sp more."
					: "Trade failed.";
				return;
			}

			foreach (var entry in _buyEntries)
				RemoveTraderStock(entry.Item, entry.Count);
			foreach (var entry in _sellEntries)
				AddTraderStock(entry.Item, entry.Count);

			_labelStatus.Text = netPayment > 0
				? $"Trade complete — you paid {netPayment} sp."
				: netPayment < 0
					? $"Trade complete — trader paid {-netPayment} sp."
					: "Trade complete — even exchange.";
			_sellEntries.Clear();
			_buyEntries.Clear();
			Refresh();
			PQ.SaveGameState();
		}

		private static List<ItemDefinition> ExpandEntries(IReadOnlyList<ItemEntry> entries)
		{
			var items = new List<ItemDefinition>();
			foreach (var entry in entries)
			{
				for (var i = 0; i < entry.Count; i++)
					items.Add(entry.Item);
			}

			return items;
		}

		private int GetTraderCount(ItemDefinition item)
		{
			var entry = FindEntry(_traderStock, item);
			return entry?.Count ?? 0;
		}

		private void AddTraderStock(ItemDefinition item, int count)
		{
			var entry = FindEntry(_traderStock, item);
			if (entry is null)
				_traderStock.Add(new ItemEntry(item, count));
			else
				entry.Count += count;
		}

		private void RemoveTraderStock(ItemDefinition item, int count)
		{
			var entry = FindEntry(_traderStock, item);
			if (entry is null)
				return;

			if (entry.Count <= count)
				_traderStock.Remove(entry);
			else
				entry.Count -= count;
		}

		private static int GetSelectedCount(IReadOnlyList<ItemEntry> entries, ItemDefinition item)
		{
			var entry = FindEntry(entries, item);
			return entry?.Count ?? 0;
		}

		private static void SetSelection(List<ItemEntry> entries, ItemDefinition item, int amount)
		{
			var entry = FindEntry(entries, item);
			if (amount <= 0)
			{
				if (entry is not null)
					entries.Remove(entry);
			}
			else if (entry is null)
			{
				entries.Add(new ItemEntry(item, amount));
			}
			else
			{
				entry.Count = amount;
			}
		}

		private static ItemEntry FindEntry(IReadOnlyList<ItemEntry> entries, ItemDefinition item)
		{
			foreach (var entry in entries)
			{
				if (ReferenceEquals(entry.Item, item) || string.Equals(entry.Item.Id, item.Id, System.StringComparison.Ordinal))
					return entry;
			}

			return null;
		}
	}
}
