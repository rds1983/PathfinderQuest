namespace PathfinderQuest.Model;

public sealed class AbilityScores
{
	public const int InitialScore = 10;
	public const int BoostAmount = 2;

	private readonly Dictionary<Ability, int> _scores = new();

	public AbilityScores()
	{
		foreach (var ability in Enum.GetValues<Ability>())
			_scores[ability] = InitialScore;
	}

	public int this[Ability ability] => _scores[ability];

	public void Boost(Ability ability)
	{
		ValidateAbility(ability);
		_scores[ability] += BoostAmount;
	}

	public void Flaw(Ability ability)
	{
		ValidateAbility(ability);
		_scores[ability] -= BoostAmount;
	}

	public int GetModifier(Ability ability)
	{
		ValidateAbility(ability);
		return GetModifier(_scores[ability]);
	}

	public static int GetModifier(int score)
	{
		return (int)Math.Floor((score - InitialScore) / 2.0);
	}

	private static void ValidateAbility(Ability ability)
	{
		if (!Enum.IsDefined(typeof(Ability), ability))
			throw new ArgumentOutOfRangeException(nameof(ability));
	}
}
