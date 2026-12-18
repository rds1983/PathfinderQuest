using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class InventoryScreen
	{
		private PathfinderCharacter _selectedMember;

		public InventoryScreen()
		{
			BuildUI();
			_buttonClose.Click += (_, _) => PQ.GameView.CloseOverlay();
			_selectedMember = PQ.Party?.Members.FirstOrDefault();
			Refresh();
		}

		private void Refresh()
		{
			_labelTitle.Text = "Inventory";
			_labelGold.Text = $"Silver: {PQ.Inventory.Gold} sp";
			RebuildParty();
			RebuildEquipment();
			RebuildItems();
		}

		private void RebuildParty()
		{
			_panelParty.Widgets.Clear();
			if (PQ.Party is null || PQ.Party.Members.Count == 0)
				return;

			foreach (var member in PQ.Party.Members)
			{
				var capturedMember = member;
				var isSelected = ReferenceEquals(member, _selectedMember);
				var button = new Button
				{
					Width = 560,
					Content = new Label
					{
						Text = $"{(isSelected ? "> " : "  ")}{member.Name} — {member.Class.Name}"
					}
				};
				button.Click += (_, _) =>
				{
					_selectedMember = capturedMember;
					_labelStatus.Text = string.Empty;
					Refresh();
				};
				_panelParty.Widgets.Add(button);
			}
		}

		private void RebuildEquipment()
		{
			_panelEquipment.Widgets.Clear();
			if (_selectedMember is null)
			{
				_labelEquipment.Text = "Equipment";
				return;
			}

			_labelEquipment.Text = $"Equipment — {_selectedMember.Name} (AC {_selectedMember.ArmorClass})";
			foreach (var slot in new[] { EquipmentSlot.Weapon, EquipmentSlot.Armor, EquipmentSlot.Shield })
			{
				_selectedMember.Equipment.TryGetValue(slot, out var equipped);
				var row = new HorizontalStackPanel { Spacing = 8, Width = 580 };
				row.Widgets.Add(new Label
				{
					Text = $"{slot}: {(equipped is null ? "(empty)" : equipped.Name)}",
					Width = 420,
					TextColor = equipped is null ? Color.Gray : Color.White
				});
				if (equipped is not null)
				{
					var capturedSlot = slot;
					var capturedItem = equipped;
					var unequip = new Button { Content = new Label { Text = "Unequip" } };
					unequip.Click += (_, _) =>
					{
						var member = _selectedMember;
						if (member is not null && PQ.Inventory.TryUnequip(member, capturedSlot))
						{
							_labelStatus.Text = $"Unequipped {capturedItem.Name} from {member.Name}.";
							Refresh();
						}
					};
					row.Widgets.Add(unequip);
				}

				_panelEquipment.Widgets.Add(row);
			}
		}

		private void RebuildItems()
		{
			_panelItems.Widgets.Clear();
			if (PQ.Inventory is null || PQ.Inventory.Items.Count == 0)
			{
				_panelItems.Widgets.Add(new Label { Text = "(empty)", TextColor = Color.Gray });
				return;
			}

			foreach (var entry in PQ.Inventory.Items.OrderBy(entry => entry.Item.Name))
			{
				var item = entry.Item;
				var row = new VerticalStackPanel { Spacing = 2, Width = 740 };
				var header = new HorizontalStackPanel { Spacing = 8, Width = 740 };
				header.Widgets.Add(new Label
				{
					Text = $"{item.Name} x{entry.Count}",
					Width = 300,
					TextColor = Color.Gold
				});

				if (_selectedMember is not null && _selectedMember.CanEquip(item))
				{
					var equip = new Button { Content = new Label { Text = "Equip" } };
					equip.Click += (_, _) =>
					{
						var member = _selectedMember;
						if (member is not null && PQ.Inventory.TryEquip(member, item))
						{
							_labelStatus.Text = $"Equipped {item.Name} on {member.Name}.";
							Refresh();
						}
					};
					header.Widgets.Add(equip);
				}

				if (item.ArmorClassBonus > 0)
				{
					header.Widgets.Add(new Label
					{
						Text = $"+{item.ArmorClassBonus} AC",
						TextColor = Color.LightGreen
					});
				}
				else if (!string.IsNullOrWhiteSpace(item.Damage))
				{
					header.Widgets.Add(new Label
					{
						Text = $"Damage: {item.Damage}",
						TextColor = Color.LightGreen
					});
				}

				row.Widgets.Add(header);
				row.Widgets.Add(new Label
				{
					Text = item.Description,
					Wrap = true,
					Width = 740,
					TextColor = Color.LightGray
				});
				_panelItems.Widgets.Add(row);
			}
		}
	}
}
