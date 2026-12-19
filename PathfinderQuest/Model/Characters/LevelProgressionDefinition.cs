namespace PathfinderQuest.Model;

public sealed class ProgressionLevelDefinition
{
	public int Level { get; init; }
	public int Experience { get; init; }
	public int FeatChoices { get; init; }
	public int AbilityChoices { get; init; }
}

public sealed class LevelProgressionDefinition
{
	public ProgressionLevelDefinition[] Levels { get; init; } = Array.Empty<ProgressionLevelDefinition>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (Levels is null || Levels.Length == 0)
		{
			errors.Add("levels must contain at least one level.");
		}
		else
		{
			for (var i = 0; i < Levels.Length; i++)
			{
				var entry = Levels[i];
				if (entry is null)
				{
					errors.Add($"levels[{i}] cannot be null.");
					continue;
				}

				if (entry.Level < 1)
					errors.Add($"levels[{i}].level must be at least 1.");
				if (entry.Experience < 0)
					errors.Add($"levels[{i}].experience cannot be negative.");
				if (entry.FeatChoices < 0)
					errors.Add($"levels[{i}].featChoices cannot be negative.");
				if (entry.AbilityChoices < 0)
					errors.Add($"levels[{i}].abilityChoices cannot be negative.");

				if (i == 0)
				{
					if (entry.Level != 1 || entry.Experience != 0)
						errors.Add("the first progression level must be level 1 with 0 experience.");
				}
				else
				{
					var previous = Levels[i - 1];
					if (previous is not null)
					{
						if (entry.Level != previous.Level + 1)
							errors.Add($"levels[{i}].level must be consecutive (expected {previous.Level + 1}).");
						if (entry.Experience <= previous.Experience)
							errors.Add($"levels[{i}].experience must be greater than the previous level threshold.");
					}
				}
			}
		}

		if (errors.Count > 0)
			throw new InvalidDataException($"Progression data is invalid: {string.Join(" ", errors)}");
	}
}
