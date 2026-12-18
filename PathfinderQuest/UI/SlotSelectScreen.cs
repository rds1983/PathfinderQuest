using System;
using System.Linq;
using Myra.Graphics2D.UI;

namespace PathfinderQuest.UI
{
	public partial class SlotSelectScreen
	{
		private readonly Button[] _slotButtons;
		private readonly Label[] _slotLabels;

		public SlotSelectScreen()
		{
			BuildUI();

			_slotButtons = new[]
			{
				_buttonSlot1, _buttonSlot2, _buttonSlot3, _buttonSlot4, _buttonSlot5,
				_buttonSlot6, _buttonSlot7, _buttonSlot8, _buttonSlot9, _buttonSlot10
			};
			_slotLabels = new[]
			{
				_labelSlot1, _labelSlot2, _labelSlot3, _labelSlot4, _labelSlot5,
				_labelSlot6, _labelSlot7, _labelSlot8, _labelSlot9, _labelSlot10
			};

			for (var i = 0; i < _slotButtons.Length; i++)
			{
				var slot = i + 1;
				_slotButtons[i].Click += (_, _) => PQ.PlaySlot(slot);
			}

			_buttonBack.Click += (_, _) => PQ.ShowScreen(new MainMenu());

			RefreshSlots();
		}

		private void RefreshSlots()
		{
			for (var i = 0; i < _slotLabels.Length; i++)
			{
				var slot = i + 1;
				_slotLabels[i].Text = GetSlotText(slot);
			}
		}

		private string GetSlotText(int slot)
		{
			if (!PQ.SaveSlots.IsUsed(slot))
				return $"Slot {slot}: Empty";

			try
			{
				var request = PQ.SaveSlots.Load(slot);
				var ancestry = PQ.Data.Ancestries.FirstOrDefault(a => a.Id == request.AncestryId);
				var characterClass = PQ.Data.Classes.FirstOrDefault(c => c.Id == request.ClassId);
				return $"Slot {slot}: {request.Name} — {ancestry?.Name ?? request.AncestryId} {characterClass?.Name ?? request.ClassId}";
			}
			catch (Exception)
			{
				return $"Slot {slot}: Unreadable save";
			}
		}
	}
}
