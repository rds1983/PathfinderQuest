using PathfinderQuest.Data;

namespace PathfinderQuest;

public sealed class GameLaunchOptions
{
	public string SaveName { get; private set; } = string.Empty;
	public string RestartSaveName { get; private set; } = string.Empty;
	public bool OpenParty { get; private set; }
	public bool OpenJournal { get; private set; }
	public string EncounterId { get; private set; } = string.Empty;
	public string DialogueId { get; private set; } = string.Empty;
	public string ShopId { get; private set; } = string.Empty;
	public string FightWith { get; private set; } = string.Empty;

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

			if (string.Equals(args[i], "--fightWith", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
			{
				options.FightWith = args[i + 1].Trim();
				i++;
				continue;
			}

			if (args[i].StartsWith("--fightWith=", StringComparison.OrdinalIgnoreCase))
			{
				options.FightWith = args[i].Substring("--fightWith=".Length).Trim();
				continue;
			}

			if (args[i] == "--restart")
			{
				if (i + 1 < args.Length)
				{
					var restartValue = args[i + 1];
					i++;
					if (SaveStore.TryValidateName(restartValue, out _))
						options.RestartSaveName = SaveStore.NormalizeName(restartValue);
				}
				continue;
			}

			if (args[i].StartsWith("--restart=", StringComparison.Ordinal))
			{
				var restartValue = args[i].Substring("--restart=".Length);
				if (SaveStore.TryValidateName(restartValue, out _))
					options.RestartSaveName = SaveStore.NormalizeName(restartValue);
				continue;
			}

			string value = null;
			if (args[i] == "--save" && i + 1 < args.Length)
			{
				value = args[i + 1];
				i++;
			}
			else if (args[i].StartsWith("--save=", StringComparison.Ordinal))
			{
				value = args[i].Substring("--save=".Length);
			}

			if (value != null && SaveStore.TryValidateName(value, out _))
				options.SaveName = SaveStore.NormalizeName(value);
		}

		return options;
	}
}
