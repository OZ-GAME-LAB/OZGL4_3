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

    public static bool Execute(EnemyIntent intent, EnemyStats source, IDamageReceiver target)
    {
        if (source == null || source.IsDead || intent.value < 0f)
            return false;

        if (!patterns.TryGetValue(intent.type, out EnemyActionPattern pattern))
        {
            Debug.LogWarning($"지원하지 않는 행동 타입 : {intent.type}");
            return false;
        }

        return pattern.Execute(intent, source, target);
    }
}
