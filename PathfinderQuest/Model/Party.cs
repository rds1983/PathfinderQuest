namespace PathfinderQuest.Model;

public sealed class Party
{
	private readonly List<PathfinderCharacter> _members = new();
	private readonly HashSet<string> _companionIds = new(StringComparer.Ordinal);

	public int MaxSize { get; }
	public IReadOnlyList<PathfinderCharacter> Members => _members;
	public IReadOnlyCollection<string> CompanionIds => _companionIds;
	public bool IsFull => _members.Count >= MaxSize;

	public Party(int maxSize)
	{
		if (maxSize < 1)
			throw new ArgumentOutOfRangeException(nameof(maxSize));
		MaxSize = maxSize;
	}

	public void AddHero(PathfinderCharacter hero)
	{
		ArgumentNullException.ThrowIfNull(hero);
		_members.Add(hero);
	}

	public bool HasCompanion(string companionId)
	{
		return _companionIds.Contains(companionId);
	}

	public bool TryRecruit(PathfinderCharacter companion, string companionId)
	{
		ArgumentNullException.ThrowIfNull(companion);
		ArgumentException.ThrowIfNullOrWhiteSpace(companionId);

		if (IsFull || HasCompanion(companionId))
			return false;

		_companionIds.Add(companionId);
		_members.Add(companion);
		return true;
	}
}
