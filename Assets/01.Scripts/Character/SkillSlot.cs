public class SkillSlot
{
    public int SlotId { get; }
    public SkillData Skill { get; private set; }
    public bool IsEmpty => Skill == null;

    bool _usedThisTurn;

    public SkillSlot(int slotId, SkillData skill = null)
    {
        SlotId = slotId;
        Skill = skill;
    }

    public bool TryGetEffect(int face, out SkillEffect effect)
    {
        effect = null;
        if (IsEmpty || _usedThisTurn) return false;
        if (Skill.requiredFace != 0 && Skill.requiredFace != face) return false;

        effect = Skill.effect;
        return true;
    }

    public void MarkUsed() => _usedThisTurn = true;
    public void ResetForTurn() => _usedThisTurn = false;
    public bool IsUsedThisTurn => _usedThisTurn;

}
