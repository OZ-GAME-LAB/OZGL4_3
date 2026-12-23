using System;
using System.Collections.Generic;

public class EnemyCombat
{
    private readonly EnemyStats stats;
    //private readonly Queue<EnemyIntent> actionQueue = new Queue<EnemyIntent>();
    private readonly Queue<EnemyTurnData> actionQueue = new();

    public int TurnNumber { get; private set; } = 1;

    private int currentActionId = 1;
    private bool hasIssuedIntent;
    private bool issuedStun;

    private List<EnemyPhaseData> phases;
    private int nextPhaseIndex;
    private bool isStunned;


    public EnemyCombat(EnemyStats stats)
    {
        this.stats = stats;
    }

    public void ResetActionCycle(List<EnemyTurnData> turns, List<EnemyPhaseData> phaseData = null)
    {
        phases = phaseData;
        nextPhaseIndex = 0;
        isStunned = false;
        issuedStun = false;
              

        TurnNumber = 1;

        ReplaceActionQueue(turns);
        InvalidateIntent();
    }

    private void ReplaceActionQueue(List<EnemyTurnData> turns)
    {
        actionQueue.Clear();

        if (turns == null)
            return;

        foreach(EnemyTurnData turn in turns)
            actionQueue.Enqueue(turn);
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

        //if (isStunned)
        //{
        //    intent = new EnemyIntent(EnemyActionType.Stunned, 0, 0f);

        //    intent.actionId = currentActionId;

        //    hasIssuedIntent = true;

        //    return true;
        //}

        //if (actionQueue.Count == 0)
        //    return false;

        //EnemyIntent nextIntent = actionQueue.Peek();

        //if (nextIntent.value < 0f)
        //    return false;

        //switch (nextIntent.type)
        //{
        //    case EnemyActionType.Attack:
        //        if (nextIntent.count < 1)
        //            return false;

        //        float damage = nextIntent.value + stats.AttackBonus;

        //        if (damage < 0f)
        //            damage = 0f;

        //        nextIntent.value = (int)(damage + 0.5f);

        //        break;

        //    case EnemyActionType.Defend:
        //    case EnemyActionType.Buff:
        //        break;

        //    default:
        //        return false;
        //}

        //nextIntent.targetId = targetId;
        //nextIntent.actionId = currentActionId;

        //intent = nextIntent;

        //issuedActionType = nextIntent.type;
        //hasIssuedIntent = true;

        return true;
    }

    public bool TryGetIntents(int turnNumber, List<EnemyIntent> result)
    {
        if (result == null)
            return false;

        result.Clear();
        hasIssuedIntent = false;

        if (stats == null || stats.IsDead || turnNumber < 1)
            return false;

        if (isStunned)
        {
            EnemyIntent stun = new(EnemyActionType.Stunned, -1, 0f);

            stun.actionId = currentActionId;
            result.Add(stun);

            issuedStun = true;
            hasIssuedIntent = true;
            return true;
        }

        if (actionQueue.Count == 0)
            return false;

        EnemyTurnData turn = actionQueue.Peek();

        if (turn == null || turn.turnActions == null)
            return false;

        if(turn.turnActions.Count == 0)
            return false;

        if (!TryGetTurnTargetType(turn, out _))
            return false;

        float attackBonus = stats.AttackBonus;

        foreach (EnemyIntent action in turn.turnActions)
        {
            EnemyIntent intent = action;

            bool invalidValue = intent.value < 0f || float.IsNaN(intent.value) || float.IsInfinity(intent.value);

            if (invalidValue)
            {
                result.Clear();
                return false;
            }

            switch (intent.type)
            {
                case EnemyActionType.Attack:
                    float damage = intent.value + attackBonus;

                    if (damage < 0f)
                        damage = 0f;

                    intent.value = (int)(damage + 0.5f);
                    break;

                case EnemyActionType.Buff:
                    attackBonus += intent.value;
                    break;
            }

            intent.targetId = -1;
            intent.actionId = currentActionId;

            result.Add(intent);
        }

        issuedStun = false;
        hasIssuedIntent = true;
        return true;
    }

    public bool CompleteAction(int actionId)
    {
        if (!hasIssuedIntent || actionId != currentActionId)
            return false;

        if (issuedStun)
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

            if (phase.pattern == null)
                break;

            if (phase.pattern.actions == null || phase.pattern.actions.Count == 0)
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

        EnemyTurnData turn = actionQueue.Peek();

        if (TryGetTurnTargetType(turn, out EnemyTargetType targetType))
            return targetType;

        Utils.LogWarning<EnemyController>("모든 행동은 타겟이 일치해야 합니다.");

        return EnemyTargetType.Front;
    }

    private bool TryGetTurnTargetType(EnemyTurnData turn, out EnemyTargetType targetType)
    {
        targetType = EnemyTargetType.Front;

        if (turn == null || turn.turnActions == null)
            return false;

        if (turn.turnActions.Count == 0)
            return false;

        targetType = turn.turnActions[0].targetType;

        bool hasTarget = false;

        foreach (EnemyIntent action in turn.turnActions)
        {
            bool needsTarget = action.type == EnemyActionType.Attack || action.type == EnemyActionType.Debuff;

            if (!needsTarget)
                continue;

            if (hasTarget && targetType != action.targetType)
                return false;

            targetType = action.targetType;
            hasTarget = true;
        }

        return true;
    }
}
