using Cysharp.Threading.Tasks;
using System.Threading;

public class DefendPattern : EnemyActionPattern
{
    public override UniTask<bool> Execute(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk)
    {
        if (source == null || source.IsDead)
            return UniTask.FromResult(false);

        if (ctk.IsCancellationRequested)
            return UniTask.FromResult(false);

        source.AddBlock((int)(intent.value + 0.5f));

        return UniTask.FromResult(true);
    }
}
