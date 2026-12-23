public class PartyMember
{
    public CharacterData Data { get; }
    public int CurrentHp { get; set; }
    public SkillSlot[] Slots { get; } = new SkillSlot[4];

    public PartyMember(CharacterData data, int partyIndex)
    {
        Data = data ?? throw new System.ArgumentNullException(nameof(data));
        CurrentHp = data.maxHp;

        var skills = data.startingSkills;
        for (int i = 0; i < 4; i++)
        {
            int slotId = partyIndex * 4 + i;
            SkillData skill = skills != null && i < skills.Count ? skills[i] : null;
            Slots[i] = new SkillSlot(slotId, skill);
        }
    }


    public TurnBuff Buff { get; } = new TurnBuff();

    public void ResetAllSlots()
    {
        foreach (var s in Slots) s.ResetForTurn();
        Buff.Reset();
    }


}
