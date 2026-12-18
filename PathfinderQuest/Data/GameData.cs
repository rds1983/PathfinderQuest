using PathfinderQuest.Model;
using PathfinderQuest.World;

namespace PathfinderQuest.Data;

public sealed record GameData
{
	public required GameSettings Settings { get; init; }
	public required IReadOnlyList<GameMap> Maps { get; init; }
	public required IReadOnlyList<AncestryDefinition> Ancestries { get; init; }
	public required IReadOnlyList<HeritageDefinition> Heritages { get; init; }
	public required IReadOnlyList<BackgroundDefinition> Backgrounds { get; init; }
	public required IReadOnlyList<FeatDefinition> Feats { get; init; }
	public required IReadOnlyList<ClassDefinition> Classes { get; init; }
	public required IReadOnlyList<SkillDefinition> Skills { get; init; }
}

public static class GameDataLoader
{
	public static GameData Load(JsonDataLoader loader)
	{
		ArgumentNullException.ThrowIfNull(loader);

		var settings = loader.LoadCategory<GameSettings>("Config");
		if (settings.Count != 1)
			throw new InvalidDataException($"Expected exactly one Config data file, found {settings.Count}.");

		var maps = loader.LoadCategory<GameMap>("Maps");
		foreach (var map in maps)
			map.EnsureValid();

		var ancestries = loader.LoadCategory<AncestryDefinition>("Ancestries");
		var heritages = loader.LoadCategory<HeritageDefinition>("Heritages");
		var backgrounds = loader.LoadCategory<BackgroundDefinition>("Backgrounds");
		var feats = loader.LoadCategory<FeatDefinition>("Feats");
		var classes = loader.LoadCategory<ClassDefinition>("Classes");
		var skills = loader.LoadCategory<SkillDefinition>("Skills");

		return new GameData
		{
			Settings = settings[0],
			Maps = maps,
			Ancestries = ancestries,
			Heritages = heritages,
			Backgrounds = backgrounds,
			Feats = feats,
			Classes = classes,
			Skills = skills
		};
	}
}
