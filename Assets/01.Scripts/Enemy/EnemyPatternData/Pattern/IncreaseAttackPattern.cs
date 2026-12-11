using System;

public class IncreaseAttackPattern : EnemyActionPattern
{
    public override bool Execute(EnemyIntent intent, EnemyStats source, IDamageReceiver target)
    {
        source.AddAttackBonus(intent.value);
        return true;
    }
}
