using PathfinderQuest.Data;

namespace PathfinderQuest;

public sealed class GameLaunchOptions
{
	public int SlotIndex { get; private set; }
	public bool OpenParty { get; private set; }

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
