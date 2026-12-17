using System.Text.Json;
using System.Text.Json.Serialization;
using Json.Schema;
using NLog;

namespace PathfinderQuest.Data;

public sealed class JsonDataLoader
{
	private const string SchemaFileName = "schema.json";

	private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
	private static readonly JsonSerializerOptions SerializerOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
		Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
	};

	private readonly string _rootDirectory;

	public JsonDataLoader(string rootDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
		_rootDirectory = Path.GetFullPath(rootDirectory);
	}

	public string RootDirectory => _rootDirectory;

	public T Load<T>(string relativeJsonPath, string relativeSchemaPath)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(relativeJsonPath);
		ArgumentException.ThrowIfNullOrWhiteSpace(relativeSchemaPath);

		var jsonPath = ResolvePath(relativeJsonPath);
		var schemaPath = ResolvePath(relativeSchemaPath);
		var schema = LoadSchema(schemaPath);
		return LoadFile<T>(jsonPath, schema);
	}

	public IReadOnlyList<T> LoadCategory<T>(string category)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(category);

		var categoryDirectory = ResolvePath(category);
		if (!Directory.Exists(categoryDirectory))
			throw new DirectoryNotFoundException($"JSON data category directory not found: '{categoryDirectory}'.");

		var schemaPath = Path.Combine(categoryDirectory, SchemaFileName);
		if (!File.Exists(schemaPath))
			throw new FileNotFoundException($"JSON schema not found for category '{category}': '{schemaPath}'.", schemaPath);

		var schema = LoadSchema(schemaPath);

		var files = Directory.EnumerateFiles(categoryDirectory, "*.json")
			.Where(file => !string.Equals(Path.GetFileName(file), SchemaFileName, StringComparison.OrdinalIgnoreCase))
			.OrderBy(file => file, StringComparer.OrdinalIgnoreCase);

		var results = new List<T>();
		foreach (var file in files)
		{
			results.Add(LoadFile<T>(file, schema));
		}

		Logger.Info("Loaded {0} JSON data file(s) from category '{1}'", results.Count, category);
		return results;
	}

	private string ResolvePath(string relativePath)
	{
		var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, relativePath));
		var rootPrefix = _rootDirectory.EndsWith(Path.DirectorySeparatorChar)
			? _rootDirectory
			: _rootDirectory + Path.DirectorySeparatorChar;

		if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase)
			&& !string.Equals(fullPath, _rootDirectory, StringComparison.OrdinalIgnoreCase))
		{
			throw new ArgumentException($"Path '{relativePath}' escapes the JSON root directory '{_rootDirectory}'.", nameof(relativePath));
		}

		return fullPath;
	}

	private static JsonSchema LoadSchema(string schemaPath)
	{
		if (!File.Exists(schemaPath))
			throw new FileNotFoundException($"JSON schema not found: '{schemaPath}'.", schemaPath);

		try
		{
			var options = new BuildOptions
			{
				SchemaRegistry = new SchemaRegistry()
			};
			return JsonSchema.FromFile(schemaPath, options);
		}
		catch (JsonException ex)
		{
			throw new JsonDataValidationException(schemaPath, new[] { $"Invalid JSON schema: {ex.Message}" }, ex);
		}
	}

	private static T LoadFile<T>(string jsonPath, JsonSchema schema)
	{
		if (!File.Exists(jsonPath))
			throw new FileNotFoundException($"JSON data file not found: '{jsonPath}'.", jsonPath);

		var jsonText = File.ReadAllText(jsonPath);
		using var document = ParseJsonDocument(jsonPath, jsonText);

		var evaluation = schema.Evaluate(document.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
		if (!evaluation.IsValid)
		{
			throw new JsonDataValidationException(jsonPath, CollectErrors(evaluation));
		}

		T result;
		try
		{
			result = JsonSerializer.Deserialize<T>(jsonText, SerializerOptions);
		}
		catch (JsonException ex)
		{
			throw new JsonDataValidationException(jsonPath, new[] { $"JSON deserialization failed: {ex.Message}" }, ex);
		}

		if (result is null)
			throw new JsonDataValidationException(jsonPath, new[] { "JSON data deserialized to null." });

		Logger.Debug("Loaded JSON data file '{0}' as {1}", jsonPath, typeof(T).Name);
		return result;
	}

	private static JsonDocument ParseJsonDocument(string jsonPath, string jsonText)
	{
		try
		{
			return JsonDocument.Parse(jsonText, new JsonDocumentOptions
			{
				CommentHandling = JsonCommentHandling.Skip,
				AllowTrailingCommas = true
			});
		}
		catch (JsonException ex)
		{
			throw new JsonDataValidationException(jsonPath, new[] { $"Malformed JSON: {ex.Message}" }, ex);
		}
	}

	private static IReadOnlyList<string> CollectErrors(EvaluationResults results)
	{
		var errors = new List<string>();
		Collect(results);
		if (errors.Count == 0)
			errors.Add("Schema validation failed.");
		return errors;

		void Collect(EvaluationResults result)
		{
			if (!result.IsValid && result.Errors is not null)
			{
				var location = result.InstanceLocation.ToString();
				foreach (var error in result.Errors)
				{
					errors.Add(string.IsNullOrEmpty(location) || location == "/"
						? $"{error.Key}: {error.Value}"
						: $"{location} ({error.Key}): {error.Value}");
				}
			}

			if (result.Details is not null)
			{
				foreach (var detail in result.Details)
					Collect(detail);
			}
		}
	}
}
