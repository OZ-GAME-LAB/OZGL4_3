using System;

public class AttackPattern : EnemyActionPattern
{
    public override bool Execute(EnemyIntent intent, BattleUnit source, BattleUnit target)
    {
        if (target == null || intent.count < 1)
            return false;

        int damage = (int)intent.value;

        for (int i = 0; i < intent.count; i++)
        {
            if (target.IsDead)
                break;

            target.TakeDamage(damage);
        }

        return true;
    }
}
