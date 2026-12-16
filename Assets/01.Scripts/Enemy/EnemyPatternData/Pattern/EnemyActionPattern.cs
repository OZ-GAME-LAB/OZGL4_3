using System;

public abstract class EnemyActionPattern
{
    public abstract bool Execute(EnemyIntent intent, BattleUnit source, BattleUnit target);
}
