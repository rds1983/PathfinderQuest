namespace PathfinderQuest.Model;

public sealed class CharacterValidationException : Exception
{
	public IReadOnlyList<string> Errors { get; }

	public CharacterValidationException(IReadOnlyList<string> errors)
		: base($"Character validation failed: {string.Join(" ", errors)}")
	{
		Errors = errors;
	}
}
