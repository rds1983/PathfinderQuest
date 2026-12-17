namespace PathfinderQuest.Model;

public static class Proficiency
{
	public static int GetBonus(ProficiencyRank rank, int level)
	{
		if (level < 0)
			throw new ArgumentOutOfRangeException(nameof(level));
		if (!Enum.IsDefined(typeof(ProficiencyRank), rank))
			throw new ArgumentOutOfRangeException(nameof(rank));

		if (rank == ProficiencyRank.Untrained)
			return 0;

		return level + (int)rank;
	}
}
