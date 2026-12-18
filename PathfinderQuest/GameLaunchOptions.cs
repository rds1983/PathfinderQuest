using PathfinderQuest.Data;

namespace PathfinderQuest;

public sealed class GameLaunchOptions
{
	public int SlotIndex { get; private set; }
	public bool OpenParty { get; private set; }
	public bool OpenJournal { get; private set; }
	public bool OpenInventory { get; private set; }
	public string EncounterId { get; private set; } = string.Empty;
	public string DialogueId { get; private set; } = string.Empty;
	public string ShopId { get; private set; } = string.Empty;

	public static GameLaunchOptions Parse(string[] args)
	{
		var options = new GameLaunchOptions();
		if (args is null)
			return options;

		for (var i = 0; i < args.Length; i++)
		{
			if (args[i] == "--party")
			{
				options.OpenParty = true;
				continue;
			}

			if (args[i] == "--journal")
			{
				options.OpenJournal = true;
				continue;
			}

			if (args[i] == "--inventory")
			{
				options.OpenInventory = true;
				continue;
			}

			if (args[i] == "--encounter" && i + 1 < args.Length)
			{
				options.EncounterId = args[i + 1];
				i++;
				continue;
			}

			if (args[i].StartsWith("--encounter=", StringComparison.Ordinal))
			{
				options.EncounterId = args[i].Substring("--encounter=".Length);
				continue;
			}

			if (args[i] == "--dialogue" && i + 1 < args.Length)
			{
				options.DialogueId = args[i + 1];
				i++;
				continue;
			}

			if (args[i].StartsWith("--dialogue=", StringComparison.Ordinal))
			{
				options.DialogueId = args[i].Substring("--dialogue=".Length);
				continue;
			}

			if (args[i] == "--shop" && i + 1 < args.Length)
			{
				options.ShopId = args[i + 1];
				i++;
				continue;
			}

			if (args[i].StartsWith("--shop=", StringComparison.Ordinal))
			{
				options.ShopId = args[i].Substring("--shop=".Length);
				continue;
			}

			string value = null;
			if (args[i] == "--slot" && i + 1 < args.Length)
			{
				value = args[i + 1];
				i++;
			}
			else if (args[i].StartsWith("--slot=", StringComparison.Ordinal))
			{
				value = args[i].Substring("--slot=".Length);
			}

			if (value != null && int.TryParse(value, out var slot) && slot >= 1 && slot <= SaveSlotStore.SlotCount)
				options.SlotIndex = slot;
		}

		return options;
	}
}
