namespace PathfinderQuest.Model;

public sealed class Party
{
	private readonly List<PathfinderCharacter> _members = new();
	private readonly List<string> _companionIds = new();

	public int MaxSize { get; }
	public IReadOnlyList<PathfinderCharacter> Members => _members;
	public IReadOnlyList<string> CompanionIds => _companionIds;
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

	public bool TryRemoveCompanion(string companionId)
	{
		if (string.IsNullOrWhiteSpace(companionId))
			return false;

		var index = _companionIds.IndexOf(companionId);
		if (index < 0)
			return false;

		_companionIds.RemoveAt(index);
		_members.RemoveAt(index + 1);
		return true;
	}

	public bool TryMoveCompanion(string companionId, int offset)
	{
		if (offset == 0 || string.IsNullOrWhiteSpace(companionId))
			return false;

		var index = _companionIds.IndexOf(companionId);
		if (index < 0)
			return false;

		var target = index + offset;
		if (target < 0 || target >= _companionIds.Count)
			return false;

		(_companionIds[index], _companionIds[target]) = (_companionIds[target], _companionIds[index]);
		(_members[index + 1], _members[target + 1]) = (_members[target + 1], _members[index + 1]);
		return true;
	}
}
