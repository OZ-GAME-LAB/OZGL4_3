using Cysharp.Threading.Tasks;
using System.Threading;

public enum DebuffType
{
    None = 0,
    Vulnerable,
    Weak,
    Poison
}

public class DebuffPattern : EnemyActionPattern
{
    public override UniTask<bool> Execute(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk)
    {
        if (ctk.IsCancellationRequested)
            return UniTask.FromResult(false);

        if(source == null || source.IsDead)
            return UniTask.FromResult(false);

        if(target == null || target.IsDead)
            return UniTask.FromResult(false);

        if(intent.value < 1f || intent.count < 1)
            return UniTask.FromResult(false);

        int debuffTime = (int)intent.value;

        bool success = target.TryApplyDebuff(intent.debuffType, debuffTime);

        return UniTask.FromResult(success);
    }
}
