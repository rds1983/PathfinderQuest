using PathfinderQuest.Data;

namespace PathfinderQuest.Model;

public static class CompanionBuilder
{
	public static CharacterBuildRequest BuildRequest(CompanionDefinition companion)
	{
		ArgumentNullException.ThrowIfNull(companion);
		return companion.Build with { Name = companion.Name };
	}

	public static PathfinderCharacter Create(GameData data, CompanionDefinition companion)
	{
		ArgumentNullException.ThrowIfNull(data);
		ArgumentNullException.ThrowIfNull(companion);
		return CharacterBuilder.Create(data, BuildRequest(companion));
	}
}
