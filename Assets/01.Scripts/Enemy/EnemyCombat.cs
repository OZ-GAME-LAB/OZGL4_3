using System;
using System.Collections.Generic;

public class EnemyCombat
{
    private readonly EnemyStats stats;
    private readonly Queue<EnemyIntent> actionQueue = new Queue<EnemyIntent>();

    public int TurnNumber { get; private set; } = 1;

    public EnemyCombat(EnemyStats stats)
    {
        this.stats = stats;
    }

    public void ResetActionCycle(List<EnemyIntent> actions)
    {
        actionQueue.Clear();

        if (actions != null)
        {
            foreach (EnemyIntent action in actions)
                actionQueue.Enqueue(action);
        }

        TurnNumber = 1;

        //stats?.ResetBlock();
        //stats?.ResetAttackBonus();
    }

    public EnemyIntent GetIntent(int turnNumber, int targetId)
    {
        if (stats == null || stats.IsDead || turnNumber < 1 || actionQueue.Count == 0)
            return default;

        EnemyIntent intent = actionQueue.Peek();
        intent.targetId = targetId;

        if (intent.type == EnemyActionType.Attack)
            intent.value += stats.AttackBonus;

        return intent;
    }

    //public bool ExecuteNextAction(EnemyIntent intent, IDamageReceiver target)
    //{
    //    if (stats == null || stats.IsDead || actionQueue.Count == 0)
    //        return false;

    //    stats.ResetBlock();
    //    if (!EnemyActionExecutor.Execute(intent, stats, target))
    //        return false;

    //    AdvancePattern();
    //    TurnNumber++;
    //    return true;
    //}

    public bool CompleteAction()
    {
        if(actionQueue.Count == 0) 
            return false;

        actionQueue.Enqueue(actionQueue.Dequeue());
        TurnNumber++;

        return true;
    }
}
