using PathfinderQuest.Data;

namespace PathfinderQuest.Model;

public static class CharacterBuilder
{
	public const int FreeAbilityBoostCount = 4;
	public const int MaxCreationAbilityScore = 18;

	public static IReadOnlyList<string> Validate(GameData data, CharacterBuildRequest request)
	{
		ArgumentNullException.ThrowIfNull(data);
		ArgumentNullException.ThrowIfNull(request);

		var errors = new List<string>();

		if (string.IsNullOrWhiteSpace(request.Name))
			errors.Add("Name is required.");

		var ancestry = data.Ancestries.FirstOrDefault(a => a.Id == request.AncestryId);
		if (ancestry is null)
			errors.Add($"Unknown ancestry '{request.AncestryId}'.");

		var heritage = data.Heritages.FirstOrDefault(h => h.Id == request.HeritageId);
		if (heritage is null)
			errors.Add($"Unknown heritage '{request.HeritageId}'.");
		else if (ancestry is not null && heritage.AncestryId != ancestry.Id)
			errors.Add($"Heritage '{heritage.Id}' does not belong to ancestry '{ancestry.Id}'.");

		var background = data.Backgrounds.FirstOrDefault(b => b.Id == request.BackgroundId);
		if (background is null)
			errors.Add($"Unknown background '{request.BackgroundId}'.");
		else if (!data.Feats.Any(f => f.Id == background.SkillFeatId))
			errors.Add($"Background '{background.Id}' references unknown feat '{background.SkillFeatId}'.");

		var characterClass = data.Classes.FirstOrDefault(c => c.Id == request.ClassId);
		if (characterClass is null)
			errors.Add($"Unknown class '{request.ClassId}'.");

		if (!Enum.IsDefined(typeof(Ability), request.KeyAbility))
			errors.Add($"Key ability '{request.KeyAbility}' is invalid.");
		else if (characterClass is not null && !characterClass.KeyAbilities.Contains(request.KeyAbility))
			errors.Add($"Key ability '{request.KeyAbility}' is not valid for class '{characterClass.Id}'.");

		ValidateFreeAncestryBoosts(request.FreeAncestryBoosts, ancestry, errors);
		ValidateFreeAbilityBoosts(request.FreeAbilityBoosts, errors);
		ValidateTrainedSkills(request.TrainedSkills, characterClass, background, errors);
		ValidateAbilityScoreLimit(ancestry, background, characterClass, request, errors);

		return errors;
	}

	public static PathfinderCharacter Create(GameData data, CharacterBuildRequest request)
	{
		ArgumentNullException.ThrowIfNull(data);
		ArgumentNullException.ThrowIfNull(request);

		var errors = Validate(data, request);
		if (errors.Count > 0)
			throw new CharacterValidationException(errors);

		var ancestry = data.Ancestries.Single(a => a.Id == request.AncestryId);
		var heritage = data.Heritages.Single(h => h.Id == request.HeritageId);
		var background = data.Backgrounds.Single(b => b.Id == request.BackgroundId);
		var characterClass = data.Classes.Single(c => c.Id == request.ClassId);
		var feat = data.Feats.Single(f => f.Id == background.SkillFeatId);

		var skillProficiencies = new Dictionary<Skill, ProficiencyRank>
		{
			[background.TrainedSkill] = ProficiencyRank.Trained
		};
		foreach (var skill in request.TrainedSkills)
			skillProficiencies[skill] = ProficiencyRank.Trained;

		return new PathfinderCharacter
		{
			Name = request.Name.Trim(),
			Ancestry = ancestry,
			Heritage = heritage,
			Background = background,
			Class = characterClass,
			KeyAbility = request.KeyAbility,
			AbilityScores = BuildAbilityScores(ancestry, background, request),
			Level = 1,
			SkillProficiencies = skillProficiencies,
			Feats = new[] { feat }
		};
	}

	private static void ValidateFreeAncestryBoosts(Ability[] boosts, AncestryDefinition ancestry, List<string> errors)
	{
		if (boosts is null)
		{
			errors.Add("Free ancestry boosts are missing.");
			return;
		}

		if (ancestry is not null && boosts.Length != ancestry.FreeAbilityBoosts)
			errors.Add($"Expected {ancestry.FreeAbilityBoosts} free ancestry boost(s), got {boosts.Length}.");

		var seen = new HashSet<Ability>();
		foreach (var ability in boosts)
		{
			if (!Enum.IsDefined(typeof(Ability), ability))
			{
				errors.Add($"Free ancestry boost '{ability}' is invalid.");
				continue;
			}

			if (!seen.Add(ability))
				errors.Add("Free ancestry boosts must target different abilities.");
		}
	}

	private static void ValidateFreeAbilityBoosts(Ability[] boosts, List<string> errors)
	{
		if (boosts is null)
		{
			errors.Add("Free ability boosts are missing.");
			return;
		}

		if (boosts.Length != FreeAbilityBoostCount)
			errors.Add($"Expected {FreeAbilityBoostCount} free ability boost(s), got {boosts.Length}.");

		var seen = new HashSet<Ability>();
		foreach (var ability in boosts)
		{
			if (!Enum.IsDefined(typeof(Ability), ability))
			{
				errors.Add($"Free ability boost '{ability}' is invalid.");
				continue;
			}

			if (!seen.Add(ability))
				errors.Add("Free ability boosts must target different abilities.");
		}
	}

	private static void ValidateTrainedSkills(Skill[] trainedSkills, ClassDefinition characterClass, BackgroundDefinition background, List<string> errors)
	{
		if (trainedSkills is null)
		{
			errors.Add("Trained skills are missing.");
			return;
		}

		if (characterClass is not null && trainedSkills.Length != characterClass.TrainedSkillCount)
			errors.Add($"Expected {characterClass.TrainedSkillCount} trained skill choice(s), got {trainedSkills.Length}.");

		var seen = new HashSet<Skill>();
		foreach (var skill in trainedSkills)
		{
			if (!Enum.IsDefined(typeof(Skill), skill))
			{
				errors.Add($"Skill '{skill}' is invalid.");
				continue;
			}

			if (!seen.Add(skill))
				errors.Add("Trained skill choices must be different.");

			if (characterClass is not null && !characterClass.ClassSkills.Contains(skill))
				errors.Add($"Skill '{skill}' is not a class skill for class '{characterClass.Id}'.");

			if (background is not null && skill == background.TrainedSkill)
				errors.Add($"Skill '{skill}' is already trained by background '{background.Id}'.");
		}
	}

	private static void ValidateAbilityScoreLimit(
		AncestryDefinition ancestry,
		BackgroundDefinition background,
		ClassDefinition characterClass,
		CharacterBuildRequest request,
		List<string> errors)
	{
		if (ancestry is null || background is null || characterClass is null)
			return;
		if (request.FreeAncestryBoosts is null || request.FreeAbilityBoosts is null)
			return;
		if (!Enum.IsDefined(typeof(Ability), request.KeyAbility) || !characterClass.KeyAbilities.Contains(request.KeyAbility))
			return;
		if (request.FreeAncestryBoosts.Length != ancestry.FreeAbilityBoosts)
			return;
		if (request.FreeAbilityBoosts.Length != FreeAbilityBoostCount)
			return;
		if (request.FreeAncestryBoosts.Any(a => !Enum.IsDefined(typeof(Ability), a)))
			return;
		if (request.FreeAbilityBoosts.Any(a => !Enum.IsDefined(typeof(Ability), a)))
			return;
		if (request.FreeAncestryBoosts.Distinct().Count() != request.FreeAncestryBoosts.Length)
			return;
		if (request.FreeAbilityBoosts.Distinct().Count() != request.FreeAbilityBoosts.Length)
			return;

		var scores = BuildAbilityScores(ancestry, background, request);
		foreach (var ability in Enum.GetValues<Ability>())
		{
			if (scores[ability] > MaxCreationAbilityScore)
				errors.Add($"Ability score '{ability}' exceeds {MaxCreationAbilityScore} during character creation (score {scores[ability]}).");
		}
	}

	private static AbilityScores BuildAbilityScores(AncestryDefinition ancestry, BackgroundDefinition background, CharacterBuildRequest request)
	{
		var scores = new AbilityScores();

		foreach (var ability in ancestry.AbilityBoosts)
			scores.Boost(ability);
		foreach (var ability in ancestry.AbilityFlaws)
			scores.Flaw(ability);
		foreach (var ability in request.FreeAncestryBoosts)
			scores.Boost(ability);
		foreach (var ability in background.AbilityBoosts)
			scores.Boost(ability);
		scores.Boost(request.KeyAbility);
		foreach (var ability in request.FreeAbilityBoosts)
			scores.Boost(ability);

		return scores;
	}
}
