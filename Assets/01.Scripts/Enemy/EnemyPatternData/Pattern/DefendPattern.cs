using System;

public class DefendPattern : EnemyActionPattern
{
    public override bool Execute(EnemyIntent intent, EnemyStats source, IDamageReceiver target)
    {
        source.GetBlock(intent.value);
        return true;
    }
}
