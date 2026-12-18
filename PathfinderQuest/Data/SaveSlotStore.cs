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
		ValidateSlot(slot);
		var path = GetSlotPath(slot);
		if (!File.Exists(path))
			throw new FileNotFoundException($"Save slot {slot} is empty.", path);

		var json = File.ReadAllText(path);
		var request = JsonSerializer.Deserialize<CharacterBuildRequest>(json, SerializerOptions);
		if (request is null)
			throw new InvalidDataException($"Save slot {slot} contains no character data.");
		return request;
	}

	public void Save(int slot, CharacterBuildRequest request)
	{
		ArgumentNullException.ThrowIfNull(request);
		ValidateSlot(slot);
		Directory.CreateDirectory(_directory);
		var json = JsonSerializer.Serialize(request, SerializerOptions);
		File.WriteAllText(GetSlotPath(slot), json);
	}

	private string GetSlotPath(int slot)
	{
		return Path.Combine(_directory, $"slot-{slot}.json");
	}

	private static void ValidateSlot(int slot)
	{
		if (slot < 1 || slot > SlotCount)
			throw new ArgumentOutOfRangeException(nameof(slot), $"Slot must be between 1 and {SlotCount}.");
	}
}
