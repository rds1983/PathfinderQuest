namespace PathfinderQuest.Model;

public enum QuestMarkerKind
{
	Npc,
	PointOfInterest,
	Location,
	Enemy
}

public sealed record QuestMarker(QuestMarkerKind Kind, string TargetId, int TileX, int TileY);

public static class QuestMarkerResolver
{
	public static IReadOnlyList<QuestMarker> Resolve(GameMap map, QuestLog questLog, IReadOnlyList<GameMap> allMaps = null)
	{
		var markers = new List<QuestMarker>();
		if (map is null || questLog is null)
			return markers;

		var seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (var quest in questLog.ActiveQuests)
		{
			var objective = questLog.GetCurrentObjective(quest);
			if (objective is null)
				continue;

			switch (objective.Type)
			{
				case QuestObjectiveType.TalkToNpc:
					if (ReferenceEquals(objective.TargetMap, map) && objective.TargetNpc is not null)
					{
						AddMarker(markers, seen, QuestMarkerKind.Npc, objective.TargetNpc.Id, objective.TargetNpc.TileX, objective.TargetNpc.TileY);
					}
					else
					{
						AddLocationMarkers(map, objective.TargetMap, markers, seen);
						AddParentLocationMarkers(map, objective.TargetMap, markers, seen);
					}
					break;

				case QuestObjectiveType.InspectPointOfInterest:
					if (ReferenceEquals(objective.TargetMap, map) && objective.TargetPointOfInterest is not null)
					{
						AddMarker(
							markers,
							seen,
							QuestMarkerKind.PointOfInterest,
							objective.TargetPointOfInterest.Id,
							objective.TargetPointOfInterest.TileX,
							objective.TargetPointOfInterest.TileY);
					}
					else
					{
						AddLocationMarkers(map, objective.TargetMap, markers, seen);
						AddParentLocationMarkers(map, objective.TargetMap, markers, seen);
					}
					break;

				case QuestObjectiveType.ConfrontEncounter:
					if (objective.TargetEncounter is null)
						break;

					var matchingEnemies = map.Enemies.Where(enemy => ReferenceEquals(enemy.Encounter, objective.TargetEncounter)).ToArray();
					if (matchingEnemies.Length > 0)
					{
						foreach (var enemy in matchingEnemies)
							AddMarker(markers, seen, QuestMarkerKind.Enemy, enemy.Id, enemy.TileX, enemy.TileY);
					}
					else if (allMaps is not null)
					{
						var encounterMap = allMaps.FirstOrDefault(candidate =>
							candidate.Enemies.Any(enemy => ReferenceEquals(enemy.Encounter, objective.TargetEncounter)));
						AddLocationMarkers(map, encounterMap, markers, seen);
						AddParentLocationMarkers(map, encounterMap, markers, seen);
					}
					break;

				case QuestObjectiveType.VisitMap:
					AddLocationMarkers(map, objective.TargetMap, markers, seen);
					AddParentLocationMarkers(map, objective.TargetMap, markers, seen);
					break;
			}
		}

		return markers;
	}

	private static void AddLocationMarkers(GameMap map, GameMap targetMap, List<QuestMarker> markers, HashSet<string> seen)
	{
		if (targetMap is null || ReferenceEquals(targetMap, map))
			return;

		foreach (var location in map.Locations.Where(location => ReferenceEquals(location.TargetMap, targetMap)))
			AddMarker(markers, seen, QuestMarkerKind.Location, location.Id, location.TileX, location.TileY);
	}

	private static void AddParentLocationMarkers(GameMap map, GameMap targetMap, List<QuestMarker> markers, HashSet<string> seen)
	{
		if (targetMap is null || targetMap.Kind != MapKind.Interior)
			return;

		foreach (var parent in targetMap.Exits
			.Select(exit => exit.TargetMap)
			.Where(parent => parent is not null && !ReferenceEquals(parent, targetMap))
			.Distinct())
		{
			AddLocationMarkers(map, parent, markers, seen);
		}
	}

	private static void AddMarker(
		List<QuestMarker> markers,
		HashSet<string> seen,
		QuestMarkerKind kind,
		string targetId,
		int tileX,
		int tileY)
	{
		if (string.IsNullOrWhiteSpace(targetId))
			return;

		var key = $"{kind}:{targetId}";
		if (seen.Add(key))
			markers.Add(new QuestMarker(kind, targetId, tileX, tileY));
	}
}
