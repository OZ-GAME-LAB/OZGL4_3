using System;

internal static class BattleSkillResolver
{
    public static bool TryUseSkill((BattleUnit Unit, PartyMember Member) player, int face, int slotId, Func<int, bool> tryAttack)
    {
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

            if (!ApplySkillEffect(effect, player.Unit, player.Member, tryAttack))
            {
                return false;
            }

            slot.MarkUsed();
            return true;
        }

        return false;
    }

    private static bool ApplySkillEffect(SkillEffect effect, BattleUnit caster, PartyMember member, Func<int, bool> tryAttack)
    {
        if (effect == null || effect.value <= 0)
        {
            return false;
        }

        switch (effect.type)
        {
            case SkillEffectType.Attack:
                int damage = caster.GetAttackDamage(member.Buff.ApplyToAttack(effect.value));
                return tryAttack(damage);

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