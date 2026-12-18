using PathfinderQuest.Data;

namespace PathfinderQuest.Model;

public sealed class GameSession
{
	public int SlotIndex { get; }
	public CharacterBuildRequest BuildRequest { get; }
	public PathfinderCharacter PlayerCharacter { get; }
	public Party Party { get; }

	public GameSession(int slotIndex, CharacterBuildRequest buildRequest, PathfinderCharacter playerCharacter, Party party)
	{
		ArgumentNullException.ThrowIfNull(buildRequest);
		ArgumentNullException.ThrowIfNull(playerCharacter);
		ArgumentNullException.ThrowIfNull(party);

		SlotIndex = slotIndex;
		BuildRequest = buildRequest;
		PlayerCharacter = playerCharacter;
		Party = party;
	}

	public void SavePartyState()
	{
		PQ.SaveSlots.Save(SlotIndex, new SaveSlotData
		{
			Character = BuildRequest,
			Companions = Party.CompanionIds.ToArray()
		});
	}
}
