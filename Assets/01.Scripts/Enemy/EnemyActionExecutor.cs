using System;
using System.Collections.Generic;
using UnityEngine;

public static class EnemyActionExecutor
{
    private static readonly Dictionary<EnemyActionType, EnemyActionPattern> patterns = new()
        {
            { EnemyActionType.Attack, new AttackPattern() },
            { EnemyActionType.Defend, new DefendPattern() },
            { EnemyActionType.Buff, new IncreaseAttackPattern() }
        };

    public static bool Execute(EnemyIntent intent, BattleUnit source, BattleUnit target)
    {
        if (source == null || source.IsDead || intent.value < 0f)
            return false;

        if (!patterns.TryGetValue(intent.type, out EnemyActionPattern pattern))
            return false;

        return pattern.Execute(intent, source, target);
    }
}
