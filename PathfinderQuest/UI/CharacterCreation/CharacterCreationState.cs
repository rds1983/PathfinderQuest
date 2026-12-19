using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI;

public sealed class CharacterCreationState
{
	private readonly HashSet<Skill> _trainedSkills = new();
	private readonly Dictionary<Ability, int> _abilityBoosts = new();

	public GameData Data { get; }
	public string Name { get; set; } = string.Empty;
	public AncestryDefinition Ancestry { get; private set; }
	public HeritageDefinition Heritage { get; private set; }
	public BackgroundDefinition Background { get; private set; }
	public ClassDefinition Class { get; private set; }
	public Ability KeyAbility { get; private set; }
	public IReadOnlyDictionary<Ability, int> AbilityBoosts => _abilityBoosts;
	public IReadOnlyCollection<Skill> TrainedSkills => _trainedSkills;

	public int FreeAncestryBoostPoints => Ancestry.FreeAbilityBoosts;
	public int TotalAbilityBoostPoints => Ancestry.FreeAbilityBoosts + CharacterBuilder.FreeAbilityBoostCount;
	public int RemainingAbilityBoostPoints => Math.Max(0, TotalAbilityBoostPoints - _abilityBoosts.Values.Sum());

	public IReadOnlyList<HeritageDefinition> AvailableHeritages =>
		Data.Heritages.Where(heritage => heritage.AncestryId == Ancestry.Id).ToArray();

	public CharacterCreationState(GameData data)
	{
		ArgumentNullException.ThrowIfNull(data);
		Data = data;

		Ancestry = data.Ancestries.FirstOrDefault(ancestry => string.Equals(ancestry.Id, "human", StringComparison.Ordinal))
			?? data.Ancestries.FirstOrDefault()
			?? throw new InvalidOperationException("No ancestries are defined.");
		Heritage = AvailableHeritages.FirstOrDefault()
			?? throw new InvalidOperationException($"No heritages are defined for ancestry '{Ancestry.Id}'.");
		Background = data.Backgrounds.FirstOrDefault()
			?? throw new InvalidOperationException("No backgrounds are defined.");
		Class = data.Classes.FirstOrDefault()
			?? throw new InvalidOperationException("No classes are defined.");

		KeyAbility = Class.KeyAbilities[0];
	}

	public void SelectAncestry(AncestryDefinition ancestry)
	{
		ArgumentNullException.ThrowIfNull(ancestry);
		if (!Data.Ancestries.Contains(ancestry))
			throw new ArgumentException($"Ancestry '{ancestry.Id}' is not part of the loaded game data.", nameof(ancestry));

		Ancestry = ancestry;
		Heritage = AvailableHeritages.FirstOrDefault()
			?? throw new InvalidOperationException($"No heritages are defined for ancestry '{ancestry.Id}'.");
		_abilityBoosts.Clear();
	}

	public void SelectHeritage(HeritageDefinition heritage)
	{
		ArgumentNullException.ThrowIfNull(heritage);
		if (heritage.AncestryId != Ancestry.Id)
			throw new ArgumentException($"Heritage '{heritage.Id}' does not belong to ancestry '{Ancestry.Id}'.", nameof(heritage));

		Heritage = heritage;
	}

	public void SelectBackground(BackgroundDefinition background)
	{
		ArgumentNullException.ThrowIfNull(background);
		if (!Data.Backgrounds.Contains(background))
			throw new ArgumentException($"Background '{background.Id}' is not part of the loaded game data.", nameof(background));

		Background = background;
	}

	public void SelectClass(ClassDefinition characterClass)
	{
		ArgumentNullException.ThrowIfNull(characterClass);
		if (!Data.Classes.Contains(characterClass))
			throw new ArgumentException($"Class '{characterClass.Id}' is not part of the loaded game data.", nameof(characterClass));

		Class = characterClass;
		if (!Class.KeyAbilities.Contains(KeyAbility))
			KeyAbility = Class.KeyAbilities[0];

		_trainedSkills.Clear();
	}

	public void SelectKeyAbility(Ability ability)
	{
		if (!Class.KeyAbilities.Contains(ability))
			throw new ArgumentOutOfRangeException(nameof(ability), $"Ability '{ability}' is not a key ability for class '{Class.Id}'.");

		KeyAbility = ability;
	}

	public int GetAbilityBoostCount(Ability ability)
	{
		ValidateAbility(ability);
		return _abilityBoosts.TryGetValue(ability, out var count) ? count : 0;
	}

	public bool CanAddAbilityBoost(Ability ability)
	{
		ValidateAbility(ability);
		if (RemainingAbilityBoostPoints <= 0)
			return false;

		var scores = PreviewAbilityScores();
		return scores[ability] + AbilityScores.BoostAmount <= CharacterBuilder.MaxCreationAbilityScore;
	}

	public bool CanRemoveAbilityBoost(Ability ability)
	{
		ValidateAbility(ability);
		return _abilityBoosts.TryGetValue(ability, out var count) && count > 0;
	}

	public void AddAbilityBoost(Ability ability)
	{
		if (!CanAddAbilityBoost(ability))
			throw new InvalidOperationException($"Cannot add an ability point to '{ability}'.");

		_abilityBoosts[ability] = GetAbilityBoostCount(ability) + 1;
	}

	public void RemoveAbilityBoost(Ability ability)
	{
		ValidateAbility(ability);
		if (!_abilityBoosts.TryGetValue(ability, out var count) || count <= 0)
			throw new InvalidOperationException($"No ability point is allocated to '{ability}'.");

		if (count == 1)
			_abilityBoosts.Remove(ability);
		else
			_abilityBoosts[ability] = count - 1;
	}

	public void SetTrainedSkill(Skill skill, bool trained)
	{
		if (!Enum.IsDefined(typeof(Skill), skill))
			throw new ArgumentOutOfRangeException(nameof(skill));

		if (trained)
			_trainedSkills.Add(skill);
		else
			_trainedSkills.Remove(skill);
	}

	public bool IsTrainedSkillSelected(Skill skill)
	{
		return _trainedSkills.Contains(skill);
	}

	private Dictionary<Ability, int> CurrentAbilityBoosts()
	{
		return _abilityBoosts
			.Where(pair => pair.Value > 0)
			.ToDictionary(pair => pair.Key, pair => pair.Value);
	}

	private Skill[] CurrentTrainedSkills()
	{
		return _trainedSkills.OrderBy(skill => skill).ToArray();
	}

	private IReadOnlyList<string> ValidateChoices()
	{
		return CharacterBuilder.Validate(
			Data,
			Name,
			Ancestry.Id,
			Heritage.Id,
			Background.Id,
			Class.Id,
			KeyAbility,
			CurrentAbilityBoosts(),
			CurrentTrainedSkills());
	}

	public IReadOnlyList<string> Validate()
	{
		return ValidateChoices();
	}

	public PathfinderCharacter CreateCharacter()
	{
		return CharacterBuilder.Create(
			Data,
			Name,
			Ancestry.Id,
			Heritage.Id,
			Background.Id,
			Class.Id,
			KeyAbility,
			CurrentAbilityBoosts(),
			CurrentTrainedSkills());
	}

	public AbilityScores PreviewAbilityScores()
	{
		return CharacterBuilder.BuildAbilityScores(Ancestry, Background, KeyAbility, CurrentAbilityBoosts());
	}

	public int PreviewMaxHitPoints
	{
		get
		{
			var scores = PreviewAbilityScores();
			return Math.Max(1, Ancestry.HitPoints + Class.HitPointsPerLevel + scores.GetModifier(Ability.Constitution));
		}
	}

	public int PreviewArmorClass => 10 + PreviewAbilityScores().GetModifier(Ability.Dexterity) + Proficiency.GetBonus(Class.DefenseRank, 1);

	public int PreviewFortitude => PreviewAbilityScores().GetModifier(Ability.Constitution) + Proficiency.GetBonus(Class.Saves.Fortitude, 1);

	public int PreviewReflex => PreviewAbilityScores().GetModifier(Ability.Dexterity) + Proficiency.GetBonus(Class.Saves.Reflex, 1);

	public int PreviewWill => PreviewAbilityScores().GetModifier(Ability.Wisdom) + Proficiency.GetBonus(Class.Saves.Will, 1);

	public int PreviewPerception => PreviewAbilityScores().GetModifier(Ability.Wisdom) + Proficiency.GetBonus(Class.PerceptionRank, 1);

	public string GetSkillDescription(Skill skill)
	{
		return Data.Skills.FirstOrDefault(definition => definition.Skill == skill)?.Description ?? skill.ToString();
	}

	private static void ValidateAbility(Ability ability)
	{
		if (!Enum.IsDefined(typeof(Ability), ability))
			throw new ArgumentOutOfRangeException(nameof(ability));
	}
}
