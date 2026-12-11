public class PartyMember
{
    public CharacterData Data { get; }
    public int CurrentHp { get; set; }
    public SkillSlot[] Slots { get; } = new SkillSlot[4];

    public PartyMember(CharacterData data, int partyIndex)
    {
        Data = data;
        CurrentHp = data.maxHp;
        for (int i = 0; i < 4; i++)
        {
            // slotId 규칙: partyIndex * 4 + slotIndex
            int slotId = partyIndex * 4 + i;
            var skill = i < data.startingSkills.Count ? data.startingSkills[i] : null;
            Slots[i] = new SkillSlot(slotId, skill);
        }
    }

    public void ResetAllSlots()
    {
        foreach (var s in Slots) s.ResetForTurn();
    }
}
