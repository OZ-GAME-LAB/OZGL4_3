using System;

public class IncreaseAttackPattern : EnemyActionPattern
{
    public override bool Execute(EnemyIntent intent, BattleUnit source, BattleUnit target)
    {
        if (source == null || source.IsDead)
            return false;

        // 공격 강화
        //source.AddAttackBonus(intent.value);
        return true;
    }
}
