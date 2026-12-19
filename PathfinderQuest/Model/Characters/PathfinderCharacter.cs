namespace PathfinderQuest.Model;

public sealed class PathfinderCharacter
{
	private readonly Dictionary<EquipmentSlot, ItemDefinition> _equipment = new();
	private readonly List<FeatDefinition> _feats = new();
	private readonly List<CombatAbilityDefinition> _selectedAbilities = new();
	private int _level = 1;
	private int _experiencePoints;
	private int _pendingFeatChoices;
	private int _pendingAbilityChoices;

	public required string Name { get; init; }
	public required AncestryDefinition Ancestry { get; init; }
	public required HeritageDefinition Heritage { get; init; }
	public required BackgroundDefinition Background { get; init; }
	public required ClassDefinition Class { get; init; }
	public required Ability KeyAbility { get; init; }
	public required AbilityScores AbilityScores { get; init; }
	public required int Level { get => _level; init => _level = value; }
	public required IReadOnlyDictionary<Skill, ProficiencyRank> SkillProficiencies { get; init; }
	public required IReadOnlyList<FeatDefinition> Feats
	{
		get => _feats;
		init
		{
			_feats.Clear();
			if (value is not null)
				_feats.AddRange(value);
		}
	}

	public int ExperiencePoints => _experiencePoints;
	public int PendingFeatChoices => _pendingFeatChoices;
	public int PendingAbilityChoices => _pendingAbilityChoices;
	public IReadOnlyList<CombatAbilityDefinition> SelectedAbilities => _selectedAbilities;
	public IReadOnlyList<CombatAbilityDefinition> Abilities => Class.Abilities.Concat(_selectedAbilities).Distinct().ToArray();

	public IReadOnlyDictionary<EquipmentSlot, ItemDefinition> Equipment => _equipment;

	public int EquipmentArmorClassBonus => _equipment.Values.Sum(item => item.ArmorClassBonus);

	public int MaxHitPoints
	{
		get
		{
			var perLevel = Class.HitPointsPerLevel + AbilityScores.GetModifier(Ability.Constitution);
			return Math.Max(1, Ancestry.HitPoints + perLevel * Level);
		}
	}

	public int ArmorClass => 10 + AbilityScores.GetModifier(Ability.Dexterity) + Proficiency.GetBonus(Class.DefenseRank, Level) + EquipmentArmorClassBonus;

	public int Fortitude => AbilityScores.GetModifier(Ability.Constitution) + Proficiency.GetBonus(Class.Saves.Fortitude, Level);

	public int Reflex => AbilityScores.GetModifier(Ability.Dexterity) + Proficiency.GetBonus(Class.Saves.Reflex, Level);

	public int Will => AbilityScores.GetModifier(Ability.Wisdom) + Proficiency.GetBonus(Class.Saves.Will, Level);

	public int Perception => AbilityScores.GetModifier(Ability.Wisdom) + Proficiency.GetBonus(Class.PerceptionRank, Level);

	public ProficiencyRank GetSkillProficiency(Skill skill)
	{
		return SkillProficiencies.TryGetValue(skill, out var rank) ? rank : ProficiencyRank.Untrained;
	}

	public int GetSkillBonus(Skill skill)
	{
		var abilityModifier = AbilityScores.GetModifier(SkillAbilities.GetAbility(skill));
		var proficiencyBonus = Proficiency.GetBonus(GetSkillProficiency(skill), Level);
		return abilityModifier + proficiencyBonus;
	}

	public bool CanChooseFeat(FeatDefinition feat)
	{
		return feat is not null && _pendingFeatChoices > 0 && !_feats.Contains(feat);
	}

	public bool TryChooseFeat(FeatDefinition feat)
	{
		if (!CanChooseFeat(feat))
			return false;

		_feats.Add(feat);
		_pendingFeatChoices--;
		return true;
	}

	public bool CanChooseAbility(CombatAbilityDefinition ability)
	{
		return ability is not null
			&& ability.Kind != CombatAbilityKind.Consumable
			&& _pendingAbilityChoices > 0
			&& !Abilities.Contains(ability);
	}

	public bool TryChooseAbility(CombatAbilityDefinition ability)
	{
		if (!CanChooseAbility(ability))
			return false;

		_selectedAbilities.Add(ability);
		_pendingAbilityChoices--;
		return true;
	}

	public bool CanEquip(ItemDefinition item)
	{
		return item is not null && item.Slot != EquipmentSlot.None;
	}

	public ItemDefinition Equip(ItemDefinition item)
	{
		ArgumentNullException.ThrowIfNull(item);
		var slot = item.Slot;
		if (slot == EquipmentSlot.None)
			throw new ArgumentException($"Item '{item.Id}' cannot be equipped.", nameof(item));

		_equipment.TryGetValue(slot, out var previous);
		_equipment[slot] = item;
		return previous;
	}

	public ItemDefinition Unequip(EquipmentSlot slot)
	{
		if (slot == EquipmentSlot.None)
			throw new ArgumentOutOfRangeException(nameof(slot));

		_equipment.Remove(slot, out var removed);
		return removed;
	}

	public void ClearEquipment()
	{
		_equipment.Clear();
	}

	internal void AdvanceProgression(int level, int experiencePoints, int featChoices, int abilityChoices)
	{
		_level = level;
		_experiencePoints = experiencePoints;
		_pendingFeatChoices += featChoices;
		_pendingAbilityChoices += abilityChoices;
	}

	internal void RestoreProgression(
		int level,
		int experiencePoints,
		int pendingFeatChoices,
		int pendingAbilityChoices,
		IEnumerable<FeatDefinition> feats,
		IEnumerable<CombatAbilityDefinition> abilities)
	{
		if (level < 1)
			throw new ArgumentOutOfRangeException(nameof(level));
		if (experiencePoints < 0)
			throw new ArgumentOutOfRangeException(nameof(experiencePoints));
		if (pendingFeatChoices < 0)
			throw new ArgumentOutOfRangeException(nameof(pendingFeatChoices));
		if (pendingAbilityChoices < 0)
			throw new ArgumentOutOfRangeException(nameof(pendingAbilityChoices));

		_level = level;
		_experiencePoints = experiencePoints;
		_pendingFeatChoices = pendingFeatChoices;
		_pendingAbilityChoices = pendingAbilityChoices;

		foreach (var feat in feats ?? Array.Empty<FeatDefinition>())
		{
			if (feat is not null && !_feats.Contains(feat))
				_feats.Add(feat);
		}

		foreach (var ability in abilities ?? Array.Empty<CombatAbilityDefinition>())
		{
			if (ability is not null && ability.Kind != CombatAbilityKind.Consumable && !Abilities.Contains(ability))
				_selectedAbilities.Add(ability);
		}
	}
}
