namespace PathfinderQuest.Model;

public sealed record ExperienceAwardResult(
	int OldLevel,
	int NewLevel,
	int ExperienceGained,
	int TotalExperience,
	int AddedFeatChoices,
	int AddedAbilityChoices);

public static class ProgressionRules
{
	public static int GetLevelForExperience(LevelProgressionDefinition progression, int experiencePoints)
	{
		ArgumentNullException.ThrowIfNull(progression);
		if (experiencePoints < 0)
			throw new ArgumentOutOfRangeException(nameof(experiencePoints));

		var level = 1;
		foreach (var entry in progression.Levels)
		{
			if (entry.Experience > experiencePoints)
				break;
			level = entry.Level;
		}

		return level;
	}

	public static int GetNextLevelExperience(LevelProgressionDefinition progression, int currentLevel)
	{
		ArgumentNullException.ThrowIfNull(progression);
		var next = progression.Levels.FirstOrDefault(entry => entry.Level > currentLevel);
		return next?.Experience ?? progression.Levels[^1].Experience;
	}

	public static ExperienceAwardResult AwardExperience(PathfinderCharacter character, LevelProgressionDefinition progression, int amount)
	{
		ArgumentNullException.ThrowIfNull(character);
		ArgumentNullException.ThrowIfNull(progression);
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount));

		var oldLevel = character.Level;
		var totalExperience = character.ExperiencePoints + amount;
		var newLevel = Math.Max(oldLevel, GetLevelForExperience(progression, totalExperience));
		var addedFeatChoices = 0;
		var addedAbilityChoices = 0;
		foreach (var entry in progression.Levels)
		{
			if (entry.Level <= oldLevel || entry.Level > newLevel)
				continue;
			addedFeatChoices += entry.FeatChoices;
			addedAbilityChoices += entry.AbilityChoices;
		}

		character.AdvanceProgression(newLevel, totalExperience, addedFeatChoices, addedAbilityChoices);
		return new ExperienceAwardResult(
			oldLevel,
			newLevel,
			amount,
			totalExperience,
			addedFeatChoices,
			addedAbilityChoices);
	}
}
