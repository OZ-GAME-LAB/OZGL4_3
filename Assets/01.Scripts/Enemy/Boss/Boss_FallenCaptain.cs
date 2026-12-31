using System.Collections.Generic; // [추가]
using UnityEngine;

public class Boss_FallenCaptain : EnemyController
{
    [SerializeField] private CombatHealthView combatHealthView;

    private int previousHp;
    private int chargeActionId = -1;
    private int chargeBreakRemaining;

    private bool isCharging;
    private bool chargeInterrupted;

    protected override void Awake()
    {
        base.Awake();
        BindHealthView(combatHealthView);

        if (stats == null)
            return;

        previousHp = stats.NowHp;
        stats.OnHealthChanged -= HandleHealthChanged;
        stats.OnHealthChanged += HandleHealthChanged;
    }

    public override bool TryGetIntents(
        int turnNumber,
        List<EnemyIntent> result)
    {
        if (!base.TryGetIntents(turnNumber, result))
        {
            ResetCharge();
            return false;
        }

        EnemyTurnData turn = combat.CurrentTurn;

        if (result[0].type == EnemyActionType.Stunned ||
            turn == null ||
            turn.chargeBreakDamage <= 0)
        {
            ResetCharge();
            return true;
        }

        if (result.Count != 1 ||
            result[0].type != EnemyActionType.Attack)
        {
            ResetCharge();
            result.Clear();

            Debug.LogWarning("차지 턴에는 공격 행동 하나만 설정해주세요.", this);

            return false;
        }

        EnemyIntent intent = result[0];

        if (!isCharging || chargeActionId != intent.actionId)
        {
            isCharging = true;
            chargeInterrupted = false;

            chargeActionId = intent.actionId;
            chargeBreakRemaining = turn.chargeBreakDamage;
            previousHp = stats.NowHp;
        }

        intent.isChargeAttack = true;
        intent.isChargeInterrupted = chargeInterrupted;
        intent.chargeBreakRemaining = chargeBreakRemaining;

        result[0] = intent;
        return true;
    }

    private void HandleHealthChanged(int hp, int maxHp, int block)
    {
        int lostHp = Mathf.Max(0, previousHp - hp);
        previousHp = hp;

        if (hp <= 0)
        {
            ResetCharge();
            return;
        }

        if (!isCharging || chargeInterrupted || lostHp == 0)
            return;

        chargeBreakRemaining = Mathf.Max(0, chargeBreakRemaining - lostHp);

        chargeInterrupted = chargeBreakRemaining == 0;

        RequestIntentRefresh();
    }

    public override bool CompleteAction(int actionId)
    {
        if (!base.CompleteAction(actionId))
            return false;

        ResetCharge();
        return true;
    }

    // [추가]
    private void ResetCharge()
    {
        isCharging = false;
        chargeInterrupted = false;

        chargeActionId = -1;
        chargeBreakRemaining = 0;
    }

    // [추가]
    protected override void OnDestroy()
    {
        if (stats != null)
            stats.OnHealthChanged -= HandleHealthChanged;

        base.OnDestroy();
    }
}