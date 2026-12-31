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

    private EnemyPhaseData pendingHpPhase;

    private List<EnemyPhaseData> phases;
    private int nextPhaseIndex;
    private bool isStunned;

    private int remainingFirstTurns;

    public EnemyTurnData CurrentTurn => actionQueue.Count > 0 ? actionQueue.Peek() : null;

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

        pendingHpPhase = null;
              
        remainingFirstTurns = 0;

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

            if (remainingFirstTurns > 0)
            {
                remainingFirstTurns--;

                if (remainingFirstTurns == 0)
                    actionQueue.Dequeue();
            }
            else
                actionQueue.Enqueue(actionQueue.Dequeue());
        }

        TurnNumber++;

        EnemyPhaseData nextPhase = pendingHpPhase;
        pendingHpPhase = null;

        if (nextPhase == null || !TryChangePhase(nextPhase))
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

            if (!IsValidPhase(phase))
                break;

            if (hpRatio > phase.hpThreshold)
                break;

            if (phase.stunOnTransition)
            {
                if (!TryChangePhase(phase))
                    break;

                changed = true;
            }
            else
                pendingHpPhase = phase;

            nextPhaseIndex++;
        }

        return changed;
    }

    public bool TryChangePhase(EnemyPhaseData phase, int transitionCount = 1)
    {
        if (stats == null || stats.IsDead)
            return false;

        if (!IsValidPhase(phase) || transitionCount < 1)
            return false;

        pendingHpPhase = null;

        List<EnemyTurnData> turns = phase.pattern.actions;

        ReplaceActionQueue(turns);

        remainingFirstTurns = phase.firstTurnOnlyOnce ? remainingFirstTurns + transitionCount : 0;

        if (phase.stunOnTransition)
            isStunned = true;

        InvalidateIntent();
        return true;
    }

    private bool IsValidPhase(EnemyPhaseData phase)
    {
        if (phase == null || phase.pattern == null)
            return false;

        List<EnemyTurnData> turns = phase.pattern.actions;

        if (turns == null || turns.Count == 0)
            return false;

        // 첫 턴을 제거한 뒤에도 반복할 행동이 있어야 함
        if (phase.firstTurnOnlyOnce && turns.Count < 2)
            return false;

        return true;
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
