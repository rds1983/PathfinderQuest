using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class QuestDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public bool StartAutomatically { get; init; }
	public string[] UnlocksQuestIds { get; init; } = Array.Empty<string>();
	[JsonIgnore]
	public QuestDefinition[] Unlocks { get; internal set; } = Array.Empty<QuestDefinition>();

	[JsonPropertyName("giverMapId")]
	[JsonConverter(typeof(MapReferenceJsonConverter))]
	public GameMap GiverMap { get; set; }

	[JsonPropertyName("giverNpcId")]
	public string GiverNpcId { get; init; } = string.Empty;

	[JsonIgnore]
	public MapNpc GiverNpc { get; set; }

	[JsonPropertyName("giverCompletedLine")]
	public string GiverCompletedLine { get; init; } = string.Empty;

	[JsonPropertyName("giverIdleLine")]
	public string GiverIdleLine { get; init; } = string.Empty;

	public QuestObjective[] Objectives { get; init; } = Array.Empty<QuestObjective>();

	public void EnsureValid(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters)
	{
		ArgumentNullException.ThrowIfNull(maps);
		ArgumentNullException.ThrowIfNull(encounters);

		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Description))
			errors.Add("description must be non-empty.");
		if (UnlocksQuestIds is null)
			errors.Add("unlocksQuestIds cannot be null.");
		else
		{
			var unlockIds = new HashSet<string>(StringComparer.Ordinal);
			foreach (var unlockId in UnlocksQuestIds)
			{
				if (string.IsNullOrWhiteSpace(unlockId))
					errors.Add("unlocksQuestIds cannot contain an empty quest id.");
				else if (string.Equals(unlockId, Id, StringComparison.Ordinal))
					errors.Add($"quest '{Id}' cannot unlock itself.");
				else if (!unlockIds.Add(unlockId))
					errors.Add($"unlocksQuestIds contains duplicate quest id '{unlockId}'.");
			}
		}
		var hasGiverMap = !string.IsNullOrWhiteSpace(GiverMap?.Id);
		var hasGiverNpc = !string.IsNullOrWhiteSpace(GiverNpcId);
		if (hasGiverMap != hasGiverNpc)
		{
			errors.Add("giverMapId and giverNpcId must be provided together.");
		}
		else if (hasGiverMap)
		{
			var giverMap = maps.FirstOrDefault(map => map.Id == GiverMap.Id);
			if (giverMap is null)
			{
				errors.Add($"references unknown giver map '{GiverMap.Id}'.");
			}
			else
			{
				GiverMap = giverMap;
				var giverNpc = giverMap.Npcs.FirstOrDefault(npc => npc.Id == GiverNpcId);
				if (giverNpc is null)
					errors.Add($"references unknown giver npc '{GiverNpcId}' on map '{giverMap.Id}'.");
				else
					GiverNpc = giverNpc;
			}
		}

		if (Objectives is null || Objectives.Length == 0)
			errors.Add("objectives must contain at least one objective.");
		else
		{
			var objectiveIds = new HashSet<string>(StringComparer.Ordinal);
			foreach (var objective in Objectives)
			{
				if (objective is null || string.IsNullOrWhiteSpace(objective.Id))
				{
					errors.Add("objectives contain an empty id.");
					continue;
				}

				if (!objectiveIds.Add(objective.Id))
					errors.Add($"duplicate objective id '{objective.Id}'.");
				if (string.IsNullOrWhiteSpace(objective.Description))
					errors.Add($"objective '{objective.Id}' has an empty description.");
				if (!string.IsNullOrEmpty(objective.GiverLine) && string.IsNullOrWhiteSpace(objective.GiverLine))
					errors.Add($"objective '{objective.Id}' has an empty giverLine.");
				if (!Enum.IsDefined(typeof(QuestObjectiveType), objective.Type))
				{
					errors.Add($"objective '{objective.Id}' has invalid type '{objective.Type}'.");
					continue;
				}

				if (objective.Type == QuestObjectiveType.VisitMap)
				{
					var target = maps.FirstOrDefault(map => map.Id == objective.TargetMap?.Id);
					if (target is null)
						errors.Add($"objective '{objective.Id}' references unknown map '{objective.TargetMap?.Id}'.");
					else
						objective.TargetMap = target;
				}
				else if (objective.Type == QuestObjectiveType.ConfrontEncounter)
				{
					var target = encounters.FirstOrDefault(encounter => encounter.Id == objective.TargetEncounter?.Id);
					if (target is null)
						errors.Add($"objective '{objective.Id}' references unknown encounter '{objective.TargetEncounter?.Id}'.");
					else
						objective.TargetEncounter = target;
				}
				else if (objective.Type == QuestObjectiveType.TalkToNpc)
				{
					var targetMap = maps.FirstOrDefault(map => map.Id == objective.TargetMap?.Id);
					if (targetMap is null)
					{
						errors.Add($"objective '{objective.Id}' references unknown map '{objective.TargetMap?.Id}'.");
					}
					else
					{
						objective.TargetMap = targetMap;
						if (string.IsNullOrWhiteSpace(objective.TargetNpcId))
							errors.Add($"objective '{objective.Id}' requires targetNpcId.");
						else
						{
							var targetNpc = targetMap.Npcs.FirstOrDefault(npc => npc.Id == objective.TargetNpcId);
							if (targetNpc is null)
								errors.Add($"objective '{objective.Id}' references unknown npc '{objective.TargetNpcId}' on map '{targetMap.Id}'.");
							else
								objective.TargetNpc = targetNpc;
						}
					}
				}
				else if (objective.Type == QuestObjectiveType.InspectPointOfInterest)
				{
					var targetMap = maps.FirstOrDefault(map => map.Id == objective.TargetMap?.Id);
					if (targetMap is null)
					{
						errors.Add($"objective '{objective.Id}' references unknown map '{objective.TargetMap?.Id}'.");
					}
					else
					{
						objective.TargetMap = targetMap;
						if (string.IsNullOrWhiteSpace(objective.TargetPointOfInterestId))
							errors.Add($"objective '{objective.Id}' requires targetPointOfInterestId.");
						else
						{
							var targetPoi = targetMap.PointsOfInterest.FirstOrDefault(poi => poi.Id == objective.TargetPointOfInterestId);
							if (targetPoi is null)
								errors.Add($"objective '{objective.Id}' references unknown point of interest '{objective.TargetPointOfInterestId}' on map '{targetMap.Id}'.");
							else
								objective.TargetPointOfInterest = targetPoi;
						}
					}
				}
			}
		}

		if (errors.Count > 0)
			throw new InvalidDataException($"Quest '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}

public sealed class QuestObjective
{
	public string Id { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public QuestObjectiveType Type { get; init; } = QuestObjectiveType.VisitMap;

	[JsonPropertyName("targetMapId")]
	[JsonConverter(typeof(MapReferenceJsonConverter))]
	public GameMap TargetMap { get; set; }

	[JsonPropertyName("targetEncounterId")]
	[JsonConverter(typeof(EncounterReferenceJsonConverter))]
	public EncounterDefinition TargetEncounter { get; set; }

	[JsonPropertyName("targetNpcId")]
	public string TargetNpcId { get; init; } = string.Empty;

	[JsonIgnore]
	public MapNpc TargetNpc { get; set; }

	[JsonPropertyName("targetPointOfInterestId")]
	public string TargetPointOfInterestId { get; init; } = string.Empty;

	[JsonIgnore]
	public MapPointOfInterest TargetPointOfInterest { get; set; }

	[JsonPropertyName("giverLine")]
	public string GiverLine { get; init; } = string.Empty;
}
