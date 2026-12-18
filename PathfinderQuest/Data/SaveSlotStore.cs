using System.Text.Json;
using System.Text.Json.Serialization;
using PathfinderQuest.Model;

namespace PathfinderQuest.Data;

public sealed class SaveSlotStore
{
	public const int SlotCount = 10;

	private static readonly JsonSerializerOptions SerializerOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		PropertyNameCaseInsensitive = true,
		WriteIndented = true,
		Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
	};

	private readonly string _directory;

	public SaveSlotStore(string directory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(directory);
		_directory = Path.GetFullPath(directory);
	}

	public string DirectoryPath => _directory;

	public bool IsUsed(int slot)
	{
		ValidateSlot(slot);
		return File.Exists(GetSlotPath(slot));
	}

	public CharacterBuildRequest Load(int slot)
	{
		return LoadData(slot).Character;
	}

	public SaveSlotData LoadData(int slot)
	{
		ValidateSlot(slot);
		var path = GetSlotPath(slot);
		if (!File.Exists(path))
			throw new FileNotFoundException($"Save slot {slot} is empty.", path);

		var json = File.ReadAllText(path);
		using var document = JsonDocument.Parse(json);

		if (document.RootElement.ValueKind == JsonValueKind.Object && HasProperty(document.RootElement, "character"))
		{
			var data = JsonSerializer.Deserialize<SaveSlotData>(json, SerializerOptions);
			if (data is null || data.Character is null)
				throw new InvalidDataException($"Save slot {slot} contains no character data.");
			return data;
		}

		var legacyRequest = JsonSerializer.Deserialize<CharacterBuildRequest>(json, SerializerOptions);
		if (legacyRequest is null)
			throw new InvalidDataException($"Save slot {slot} contains no character data.");
		return new SaveSlotData { Character = legacyRequest };
	}

	public void Save(int slot, CharacterBuildRequest request)
	{
		ArgumentNullException.ThrowIfNull(request);
		Save(slot, new SaveSlotData { Character = request });
	}

	public void Save(int slot, SaveSlotData data)
	{
		ArgumentNullException.ThrowIfNull(data);
		if (data.Character is null)
			throw new ArgumentException("Save data must contain a character.", nameof(data));

		ValidateSlot(slot);
		Directory.CreateDirectory(_directory);
		var json = JsonSerializer.Serialize(data, SerializerOptions);
		File.WriteAllText(GetSlotPath(slot), json);
	}

	private string GetSlotPath(int slot)
	{
		return Path.Combine(_directory, $"slot-{slot}.json");
	}

	private static bool HasProperty(JsonElement element, string propertyName)
	{
		foreach (var property in element.EnumerateObject())
		{
			if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
				return true;
		}

		return false;
	}

	private static void ValidateSlot(int slot)
	{
		if (slot < 1 || slot > SlotCount)
			throw new ArgumentOutOfRangeException(nameof(slot), $"Slot must be between 1 and {SlotCount}.");
	}
}
