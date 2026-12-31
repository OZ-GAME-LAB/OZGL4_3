using Cysharp.Threading.Tasks;
using System.Threading;

public class ChargeAttackPattern : AttackPattern
{
    public override UniTask<bool> Execute(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk)
    {
        if (source == null || source.IsDead || ctk.IsCancellationRequested)
            return UniTask.FromResult(false);

        if (intent.isChargeInterrupted)
            return UniTask.FromResult(true);

        return base.Execute(intent, source, target, ctk);
    }
}