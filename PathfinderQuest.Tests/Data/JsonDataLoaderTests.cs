using PathfinderQuest.Data;

namespace PathfinderQuest.Tests.Data;

public sealed class JsonDataLoaderTests : IDisposable
{
	private const string SettingsSchema = """
		{
			"$schema": "https://json-schema.org/draft/2020-12/schema",
			"type": "object",
			"properties": {
				"title": { "type": "string", "minLength": 1 },
				"maxPartySize": { "type": "integer", "minimum": 1, "maximum": 4 }
			},
			"required": ["title", "maxPartySize"],
			"additionalProperties": false
		}
		""";

	private readonly string _root;

	public JsonDataLoaderTests()
	{
		_root = Path.Combine(Path.GetTempPath(), "PathfinderQuestTests", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(_root);
	}

	public void Dispose()
	{
		if (Directory.Exists(_root))
			Directory.Delete(_root, recursive: true);
	}

	[Fact]
	public void LoadCategory_ValidFiles_DeserializesAllDataFilesAndSkipsSchema()
	{
		WriteCategory("Config",
			SettingsSchema,
			("a.json", """{ "title": "First", "maxPartySize": 2 }"""),
			("b.json", """{ "title": "Second", "maxPartySize": 4 }"""));

		var loader = new JsonDataLoader(_root);
		var results = loader.LoadCategory<GameSettings>("Config");

		Assert.Equal(2, results.Count);
		Assert.Equal("First", results[0].Title);
		Assert.Equal(2, results[0].MaxPartySize);
		Assert.Equal("Second", results[1].Title);
		Assert.Equal(4, results[1].MaxPartySize);
	}

	[Fact]
	public void LoadCategory_SchemaViolation_ThrowsWithErrors()
	{
		WriteCategory("Config",
			SettingsSchema,
			("bad.json", """{ "title": "Test", "maxPartySize": 5 }"""));

		var loader = new JsonDataLoader(_root);
		var ex = Assert.Throws<JsonDataValidationException>(() => loader.LoadCategory<GameSettings>("Config"));

		Assert.EndsWith("bad.json", ex.FilePath);
		Assert.NotEmpty(ex.Errors);
		Assert.Contains(ex.Errors, error => error.Contains("maxPartySize", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void LoadCategory_MissingRequiredProperty_ThrowsWithErrors()
	{
		WriteCategory("Config",
			SettingsSchema,
			("missing.json", """{ "title": "Test" }"""));

		var loader = new JsonDataLoader(_root);
		var ex = Assert.Throws<JsonDataValidationException>(() => loader.LoadCategory<GameSettings>("Config"));

		Assert.NotEmpty(ex.Errors);
		Assert.Contains(ex.Errors, error => error.Contains("maxPartySize", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void LoadCategory_UnknownProperty_ThrowsWithErrors()
	{
		WriteCategory("Config",
			SettingsSchema,
			("extra.json", """{ "title": "Test", "maxPartySize": 4, "unknown": true }"""));

		var loader = new JsonDataLoader(_root);
		var ex = Assert.Throws<JsonDataValidationException>(() => loader.LoadCategory<GameSettings>("Config"));

		Assert.NotEmpty(ex.Errors);
		Assert.Contains(ex.Errors, error => error.Contains("unknown", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void LoadCategory_MalformedJson_ThrowsWithErrors()
	{
		WriteCategory("Config",
			SettingsSchema,
			("broken.json", "{ not valid json"));

		var loader = new JsonDataLoader(_root);
		var ex = Assert.Throws<JsonDataValidationException>(() => loader.LoadCategory<GameSettings>("Config"));

		Assert.NotEmpty(ex.Errors);
		Assert.Contains(ex.Errors, error => error.Contains("Malformed JSON", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void LoadCategory_MissingCategoryDirectory_Throws()
	{
		var loader = new JsonDataLoader(_root);

		Assert.Throws<DirectoryNotFoundException>(() => loader.LoadCategory<GameSettings>("DoesNotExist"));
	}

	[Fact]
	public void LoadCategory_MissingSchema_Throws()
	{
		WriteCategory("NoSchema", SettingsSchema, ("data.json", """{ "title": "Test", "maxPartySize": 4 }"""));
		File.Delete(Path.Combine(_root, "NoSchema", "schema.json"));

		var loader = new JsonDataLoader(_root);

		Assert.Throws<FileNotFoundException>(() => loader.LoadCategory<GameSettings>("NoSchema"));
	}

	[Fact]
	public void Load_SingleFileWithSchema_ReturnsDeserializedObject()
	{
		WriteCategory("Config",
			SettingsSchema,
			("game.json", """{ "title": "Single", "maxPartySize": 3 }"""));

		var loader = new JsonDataLoader(_root);
		var settings = loader.Load<GameSettings>(
			Path.Combine("Config", "game.json"),
			Path.Combine("Config", "schema.json"));

		Assert.Equal("Single", settings.Title);
		Assert.Equal(3, settings.MaxPartySize);
	}

	[Fact]
	public void Load_PathOutsideRoot_ThrowsArgumentException()
	{
		var loader = new JsonDataLoader(_root);

		Assert.Throws<ArgumentException>(() => loader.Load<GameSettings>(
			Path.Combine("..", "outside.json"),
			Path.Combine("Config", "schema.json")));
	}

	[Fact]
	public void ShippedConfigData_LoadsSuccessfully()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));

		var settings = Assert.Single(loader.LoadCategory<GameSettings>("Config"));

		Assert.Equal("Pathfinder Quest", settings.Title);
		Assert.Equal(4, settings.MaxPartySize);
	}

	private void WriteCategory(string category, string schema, params (string FileName, string Content)[] files)
	{
		var categoryDirectory = Path.Combine(_root, category);
		Directory.CreateDirectory(categoryDirectory);
		File.WriteAllText(Path.Combine(categoryDirectory, "schema.json"), schema);

		foreach (var (fileName, content) in files)
			File.WriteAllText(Path.Combine(categoryDirectory, fileName), content);
	}
}
