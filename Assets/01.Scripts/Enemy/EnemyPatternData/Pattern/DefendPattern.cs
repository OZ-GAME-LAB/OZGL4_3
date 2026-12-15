using System;

public class DefendPattern : EnemyActionPattern
{
    public override bool Execute(EnemyIntent intent, BattleUnit source, BattleUnit target)
    {
        if (source == null || source.IsDead)
            return false;

        source.AddBlock((int)(intent.value + 0.5f));
        return true;
    }
}
