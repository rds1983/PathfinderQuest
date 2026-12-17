namespace PathfinderQuest.Data;

public sealed class JsonDataValidationException : Exception
{
	public string FilePath { get; }
	public IReadOnlyList<string> Errors { get; }

	public JsonDataValidationException(string filePath, IReadOnlyList<string> errors, Exception innerException = null)
		: base($"JSON data validation failed for '{filePath}': {string.Join("; ", errors)}", innerException)
	{
		FilePath = filePath;
		Errors = errors;
	}
}
