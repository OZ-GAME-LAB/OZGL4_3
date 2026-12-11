using System;

public abstract class EnemyActionPattern
{
    public abstract bool Execute(EnemyIntent intent, EnemyStats source, IDamageReceiver target);
}
