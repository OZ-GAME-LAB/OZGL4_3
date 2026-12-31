using Cysharp.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;

public static class EnemyActionExecutor
{
    private static readonly Dictionary<EnemyActionType, EnemyActionPattern> patterns = new()
        {
            { EnemyActionType.Attack, new AttackPattern() },
            { EnemyActionType.Defend, new DefendPattern() },
            { EnemyActionType.Buff, new IncreaseAttackPattern() },
            { EnemyActionType.Debuff, new DebuffPattern() }
        };

    private static readonly ChargeAttackPattern chargeAttackPattern = new();

    public static UniTask<bool> Execute(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk)
    {
        if (source == null || source.IsDead)
            return UniTask.FromResult(false);

        if(ctk.IsCancellationRequested)
            return UniTask.FromResult(false);

        bool invalidValue = intent.value < 0f || float.IsNaN(intent.value) || float.IsInfinity(intent.value);

        if(invalidValue)
            return UniTask.FromResult(false);

        if (intent.type == EnemyActionType.Stunned)
            return UniTask.FromResult(true);

        if (intent.type == EnemyActionType.Attack && intent.isChargeAttack)
            return chargeAttackPattern.Execute(intent, source, target, ctk);

        if (!patterns.TryGetValue(intent.type, out EnemyActionPattern pattern))
            return UniTask.FromResult(false);

        return pattern.Execute(intent, source, target, ctk);
    }
}
