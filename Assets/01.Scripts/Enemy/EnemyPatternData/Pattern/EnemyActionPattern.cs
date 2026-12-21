using Cysharp.Threading.Tasks;
using System.Threading;

public abstract class EnemyActionPattern
{
    public abstract UniTask<bool> Execute(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk);
}
