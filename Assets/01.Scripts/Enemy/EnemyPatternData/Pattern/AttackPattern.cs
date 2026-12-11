using System;

public class AttackPattern : EnemyActionPattern
{
    public override bool Execute(EnemyIntent intent, EnemyStats source, IDamageReceiver target)
    {
        if (target == null || intent.count < 1)
            return false;

        for (int hit = 0; hit < intent.count; hit++)
            target.TakeDamage(intent.value);

        return true;
    }
}
