using Cysharp.Threading.Tasks;
using System.Threading;

public class IncreaseAttackPattern : EnemyActionPattern
{
    public override UniTask<bool> Execute(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk)
    {
        if (source == null || source.IsDead)
            return UniTask.FromResult(false);

        if (ctk.IsCancellationRequested)
            return UniTask.FromResult(false);

        BattleUnit receiver = intent.targetType == EnemyTargetType.All ? target : source;

        if (receiver == null || receiver.IsDead)
            return UniTask.FromResult(false);

        // 공격 강화
        receiver.AddAttackBonus(intent.value);

        return UniTask.FromResult(true);
    }
}
