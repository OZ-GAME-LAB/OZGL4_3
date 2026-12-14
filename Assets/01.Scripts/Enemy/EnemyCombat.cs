using System;
using System.Collections.Generic;

public class EnemyCombat
{
    private readonly EnemyStats stats;
    private readonly Queue<EnemyIntent> actionQueue = new Queue<EnemyIntent>();

    public int TurnNumber { get; private set; } = 1;

    private int currentActionId = 1;
    private bool hasIssuedIntent;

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

        currentActionId++;
        hasIssuedIntent = false;

        //stats?.ResetBlock();
        //stats?.ResetAttackBonus();
    }

    public bool TryGetIntent(int turnNumber, int targetId, out EnemyIntent intent)
    {
        intent = default;

        if (stats == null || stats.IsDead || turnNumber < 1 || actionQueue.Count == 0)
            return false;

        EnemyIntent nextIntent = actionQueue.Peek();

        if (nextIntent.value < 0f)
            return false;

        switch (nextIntent.type)
        {
            case EnemyActionType.Attack:
                if (nextIntent.count < 1)
                    return false;

                float damage = nextIntent.value + stats.AttackBonus;

                if (damage < 0f)
                    damage = 0f;

                nextIntent.value = (int)(damage + 0.5f);

                break;

            case EnemyActionType.Defend:
            case EnemyActionType.Buff:
                break;

            default:
                return false;
        }

        nextIntent.targetId = targetId;
        nextIntent.actionId = currentActionId;

        intent = nextIntent;
        hasIssuedIntent = true;
        return true;
    }

    //public EnemyIntent GetIntent(int turnNumber, int targetId)
    //{
    //    //if (stats == null || stats.IsDead || turnNumber < 1 || actionQueue.Count == 0)
    //    //    return default;

    //    //EnemyIntent intent = actionQueue.Peek();
    //    //intent.targetId = targetId;

    //    //if (intent.type == EnemyActionType.Attack)
    //    //    intent.value += stats.AttackBonus;

    //    //return intent;

    //    TryGetIntent(turnNumber, targetId, out EnemyIntent intent);
    //    return intent;
    //}

    public bool CompleteAction(int actionId)
    {
        if (!hasIssuedIntent || actionId != currentActionId)
            return false;

        if(actionQueue.Count == 0) 
            return false;

        actionQueue.Enqueue(actionQueue.Dequeue());
        TurnNumber++;
        currentActionId++;
        hasIssuedIntent = false;

        return true;
    }
}
