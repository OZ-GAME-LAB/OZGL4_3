internal static class BattleSkillResolver
{
    public static bool TryUseSkill((BattleUnit Unit, PartyMember Member) player, int face, int slotId, BattleUnit target, EnemyMarks marks, out SkillEffectType appliedType)
    {
        appliedType = default;

        if (face < 1 || face > 6 || player.Unit == null || player.Unit.IsDead || player.Member == null)
        {
            return false;
        }

        foreach (SkillSlot slot in player.Member.Slots)
        {
            if (slot == null || slot.SlotId != slotId)
            {
                continue;
            }

            if (!slot.TryGetEffect(face, out SkillEffect effect))
            {
                return false;
            }

            if (!ApplySkillEffect(effect, player.Unit, player.Member, target, marks))
            {
                return false;
            }

            appliedType = effect.type;
            slot.MarkUsed();
            return true;
        }

        return false;
    }

    private static bool ApplySkillEffect(SkillEffect effect, BattleUnit caster, PartyMember member, BattleUnit target, EnemyMarks marks)
    {
        if (effect == null || effect.value <= 0)
        {
            return false;
        }

        if ((effect.type == SkillEffectType.Attack || effect.type == SkillEffectType.Mark) && (target == null || target.IsDead))
        {
            return false;
        }

        switch (effect.type)
        {
            case SkillEffectType.Attack:
                int damage = MarkRules.CalcDamage(effect.value, member.Buff.AttackBonus, marks.IsMarked(target.Id), effect.doubleIfMarked, 1f);
                target.TakeDamage(caster.GetAttackDamage(damage));
                return true;

            case SkillEffectType.Heal:
                if (!caster.TryHeal(effect.value))
                {
                    return false;
                }

                member.CurrentHp = caster.CurrentHP;
                return true;

            case SkillEffectType.Mark:
                marks.Apply(target.Id, effect.value);
                return true;

            case SkillEffectType.Defense:
                caster.AddBlock(effect.value);
                return true;

            case SkillEffectType.AttackBoost:
                member.Buff.AddAttackBonus(effect.value);
                return true;

            default:
                return false;
        }
    }
}