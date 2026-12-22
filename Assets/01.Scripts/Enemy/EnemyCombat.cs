using System;
using System.Collections.Generic;

public class EnemyCombat
{
    private readonly EnemyStats stats;
    private readonly Queue<EnemyIntent> actionQueue = new Queue<EnemyIntent>();

    public int TurnNumber { get; private set; } = 1;

    private int currentActionId = 1;
    private bool hasIssuedIntent;

    private List<EnemyPhaseData> phases;
    private int nextPhaseIndex;
    private bool isStunned;

    private EnemyActionType issuedActionType;

    public EnemyCombat(EnemyStats stats)
    {
        this.stats = stats;
    }

    public void ResetActionCycle(List<EnemyIntent> actions, List<EnemyPhaseData> phaseData = null)
    {
        phases = phaseData;
        nextPhaseIndex = 0;
        isStunned = false;
              

        TurnNumber = 1;

        ReplaceActionQueue(actions);
        InvalidateIntent();
    }

    private void ReplaceActionQueue(List<EnemyIntent> actions)
    {
        actionQueue.Clear();

        if (actions == null)
            return;

        foreach(EnemyIntent action in actions)
            actionQueue.Enqueue(action);
    }

    private void InvalidateIntent()
    {
        currentActionId++;
        hasIssuedIntent = false;
    }

    public bool TryGetIntent(int turnNumber, int targetId, out EnemyIntent intent)
    {
        intent = default;

        if (stats == null || stats.IsDead || turnNumber < 1)
            return false;

        if (isStunned)
        {
            intent = new EnemyIntent(EnemyActionType.Stunned, 0, 0f);

            intent.actionId = currentActionId;

            issuedActionType = EnemyActionType.Stunned;
            hasIssuedIntent = true;

            return true;
        }

        if (actionQueue.Count == 0)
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

        issuedActionType = nextIntent.type;
        hasIssuedIntent = true;

        return true;
    }

    public bool CompleteAction(int actionId)
    {
        if (!hasIssuedIntent || actionId != currentActionId)
            return false;

        if (issuedActionType == EnemyActionType.Stunned)
        {
            if (!isStunned)
                return false;

            isStunned = false;
        }
        else
        {
            if (actionQueue.Count == 0)
                return false;
            
            actionQueue.Enqueue(actionQueue.Dequeue());
        }

        TurnNumber++;
        InvalidateIntent();

        return true;
    }

    public bool ApplyStun()
    {
        if (stats == null || stats.IsDead || isStunned)
            return false;

        isStunned = true;
        InvalidateIntent();

        return true;
    }

    public bool TryChangePhase()
    {
        if (stats == null || stats.IsDead || phases == null)
            return false;

        bool changed = false;
        float hpRatio = (float)stats.NowHp / stats.MaxHp;

        // 체력 비율을 계산에 페이즈 변경
        while (nextPhaseIndex < phases.Count)
        {
            EnemyPhaseData phase = phases[nextPhaseIndex];

            if (phase == null)
                break;

            if (hpRatio > phase.hpThreshold)
                break;

            if (phase.pattern == null || phase.pattern.actions == null || phase.pattern.actions.Count == 0)
                break;

            ReplaceActionQueue(phase.pattern.actions);

            if (phase.stunOnTransition)
                isStunned = true;

            nextPhaseIndex++;
            changed = true;
        }

        if (changed)
            InvalidateIntent();

        return changed;
    }

    public EnemyTargetType GetTargetType()
    {
        if (isStunned || actionQueue.Count == 0)
            return EnemyTargetType.Front;

        return actionQueue.Peek().targetType;
    }
}
