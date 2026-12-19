using System;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	internal sealed class CombatPortrait : Image
	{
		public CombatPortrait(Combatant combatant, int size)
		{
			ArgumentNullException.ThrowIfNull(combatant);
			Width = size;
			Height = size;
			ResizeMode = ImageResizeMode.KeepAspectRatio;
			var region = ResolveRegion(combatant);
			if (region is not null)
				Renderable = region;
		}

		private static TextureRegion ResolveRegion(Combatant combatant)
		{
			if (combatant.Team == CombatTeam.Party
				&& PQ.PortraitAtlas is not null
				&& PQ.Party is not null)
			{
				var member = PQ.Party.Members.FirstOrDefault(candidate => string.Equals(candidate.Name, combatant.Name, StringComparison.Ordinal));
				if (member is not null && PQ.PortraitAtlas.Regions.TryGetValue($"portrait-{member.Class.Id}", out var portraitRegion))
					return portraitRegion;
			}

			if (combatant.Team == CombatTeam.Enemies
				&& PQ.BattleAtlas is not null
				&& PQ.BattleAtlas.Regions.TryGetValue(GetEnemyRegionId(combatant), out var enemyRegion))
			{
				return enemyRegion;
			}

			if (PQ.PortraitAtlas is not null && PQ.PortraitAtlas.Regions.TryGetValue("portrait-fighter", out var fallback))
				return fallback;
			return null;
		}

		private static string GetEnemyRegionId(Combatant combatant)
		{
			if (!string.IsNullOrWhiteSpace(combatant.SpriteId))
				return combatant.SpriteId;

			var lower = combatant.Name.ToLowerInvariant();
			if (lower.Contains("wolf"))
				return "enemy-wolf";
			if (lower.Contains("spider"))
				return "enemy-spider";
			if (lower.Contains("troll") || lower.Contains("dragon"))
				return "enemy-troll";
			if (lower.Contains("statue") || lower.Contains("sentinel"))
				return "enemy-statue";
			if (lower.Contains("bandit") || lower.Contains("skeleton") || lower.Contains("zombie"))
				return "enemy-bandit";
			return "enemy-goblin";
		}
	}
}
