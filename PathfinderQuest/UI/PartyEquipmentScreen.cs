using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class PartyEquipmentScreen
	{
		private readonly PathfinderCharacter _character;
		private readonly Action _onClose;

		public PartyEquipmentScreen(PathfinderCharacter character, Action onClose)
		{
			ArgumentNullException.ThrowIfNull(character);
			ArgumentNullException.ThrowIfNull(onClose);
			_character = character;
			_onClose = onClose;
			BuildUI();

			_labelTitle.Text = $"{character.Name} — Equipment";
			_buttonClose.Click += (_, _) => _onClose();
			Refresh();
		}

		private void Refresh()
		{
			_labelEquipmentTitle.Text = $"Equipment — AC {_character.ArmorClass}";
			_labelGold.Text = $"Silver: {PQ.Inventory.Gold} sp";
			RebuildEquipment();
			RebuildItems();
		}

		private void RebuildEquipment()
		{
			_panelEquipment.Widgets.Clear();
			foreach (var slot in new[] { EquipmentSlot.Weapon, EquipmentSlot.Armor, EquipmentSlot.Shield })
			{
				_character.Equipment.TryGetValue(slot, out var equipped);
				var row = new HorizontalStackPanel { Spacing = 8, Width = 580 };
				row.Widgets.Add(new Label
				{
					Text = $"{slot}: {(equipped is null ? "(empty)" : equipped.Name)}",
					Width = 390,
					TextColor = equipped is null ? Color.Gray : Color.White
				});
				if (equipped is not null)
				{
					var capturedSlot = slot;
					var capturedItem = equipped;
					var unequip = new Button { Content = new Label { Text = "Unequip" } };
					unequip.Click += (_, _) =>
					{
						if (PQ.Inventory.TryUnequip(_character, capturedSlot))
						{
							_labelStatus.Text = $"Unequipped {capturedItem.Name}.";
							Refresh();
							PQ.SaveGameState();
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
			if (PQ.Inventory.Items.Count == 0)
			{
				_panelItems.Widgets.Add(new Label { Text = "(empty)", TextColor = Color.Gray });
				return;
			}

			foreach (var entry in PQ.Inventory.Items.OrderBy(entry => entry.Item.Name))
			{
				var item = entry.Item;
				var row = new HorizontalStackPanel { Spacing = 8, Width = 700 };
				row.Widgets.Add(new Label
				{
					Text = $"{item.Name} x{entry.Count}",
					Width = 280,
					TextColor = Color.Gold
				});
				row.Widgets.Add(new Label
				{
					Text = item.ArmorClassBonus > 0
						? $"+{item.ArmorClassBonus} AC"
						: !string.IsNullOrWhiteSpace(item.Damage)
							? $"Damage: {item.Damage}"
							: item.Kind.ToString(),
					Width = 230,
					TextColor = Color.LightGreen
				});
				if (_character.CanEquip(item))
				{
					var equip = new Button { Content = new Label { Text = "Equip" } };
					equip.Click += (_, _) =>
					{
						if (PQ.Inventory.TryEquip(_character, item))
						{
							_labelStatus.Text = $"Equipped {item.Name} on {_character.Name}.";
							Refresh();
							PQ.SaveGameState();
						}
					};
					row.Widgets.Add(equip);
				}

				_panelItems.Widgets.Add(row);
			}
		}
	}
}
