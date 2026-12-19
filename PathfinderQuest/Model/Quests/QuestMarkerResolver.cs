namespace PathfinderQuest.Model;

public enum QuestMarkerKind
{
	Npc,
	PointOfInterest,
	Location,
	Door,
	Exit,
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
						AddTravelMarkers(map, objective.TargetMap, markers, seen);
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
						AddTravelMarkers(map, objective.TargetMap, markers, seen);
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
						AddTravelMarkers(map, encounterMap, markers, seen);
					}
					break;

				case QuestObjectiveType.VisitMap:
					AddTravelMarkers(map, objective.TargetMap, markers, seen);
					break;
			}
		}

		return markers;
	}

	private static void AddTravelMarkers(GameMap map, GameMap targetMap, List<QuestMarker> markers, HashSet<string> seen)
	{
		if (targetMap is null || ReferenceEquals(targetMap, map))
			return;

		var added = AddDirectMarkers(map, targetMap, markers, seen);
		if (!added && targetMap.Kind == MapKind.Interior)
		{
			foreach (var parent in targetMap.Exits
				.Select(exit => exit.TargetMap)
				.Where(parent => parent is not null && !ReferenceEquals(parent, targetMap))
				.Distinct())
			{
				if (AddDirectMarkers(map, parent, markers, seen))
				{
					added = true;
					break;
				}
			}
		}

		if (added)
			return;

		if (map.Kind == MapKind.Town)
		{
			foreach (var exit in map.Exits.Where(exit => exit.TargetMap is not null && exit.TargetMap.Kind == MapKind.Overworld))
				AddMarker(markers, seen, QuestMarkerKind.Exit, exit.Id, exit.TileX, exit.TileY);
		}
		else if (map.Kind == MapKind.Interior)
		{
			foreach (var exit in map.Exits)
				AddMarker(markers, seen, QuestMarkerKind.Exit, exit.Id, exit.TileX, exit.TileY);
		}
	}

	private static bool AddDirectMarkers(GameMap map, GameMap targetMap, List<QuestMarker> markers, HashSet<string> seen)
	{
		var added = false;
		foreach (var location in map.Locations.Where(location => ReferenceEquals(location.TargetMap, targetMap)))
		{
			AddMarker(markers, seen, QuestMarkerKind.Location, location.Id, location.TileX, location.TileY);
			added = true;
		}

		foreach (var door in map.Doors.Where(door => ReferenceEquals(door.TargetMap, targetMap)))
		{
			AddMarker(markers, seen, QuestMarkerKind.Door, door.Id, door.TileX, door.TileY);
			added = true;
		}

		foreach (var exit in map.Exits.Where(exit => ReferenceEquals(exit.TargetMap, targetMap)))
		{
			AddMarker(markers, seen, QuestMarkerKind.Exit, exit.Id, exit.TileX, exit.TileY);
			added = true;
		}

		return added;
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
