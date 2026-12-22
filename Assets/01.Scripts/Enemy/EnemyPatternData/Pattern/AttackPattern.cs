using Cysharp.Threading.Tasks;
using System;
using System.Threading;

public class AttackPattern : EnemyActionPattern
{
    private const float hitDelay = 0.2f;

    public override async UniTask<bool> Execute(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk)
    {
        if (source == null || source.IsDead)
            return false;

        if (target == null || target.IsDead)
            return false;

        if (intent.count < 1 || ctk.IsCancellationRequested)
            return false;

        bool isvalidDelay = hitDelay < 0f || float.IsNaN(hitDelay) || float.IsInfinity(hitDelay);

        if (isvalidDelay)
            return false;

        int damage = (int)intent.value;

        for (int i = 0; i < intent.count; i++)
        {
            if (ctk.IsCancellationRequested || source.IsDead)
                return false;

            if (target.IsDead)
                break;

            target.TakeDamage(damage);

            bool isLastHit = i == intent.count - 1;

            if (isLastHit || target.IsDead)
                break;

            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(hitDelay), ctk.IsCancellationRequested);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }

        return true;
    }
}
