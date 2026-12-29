using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

internal sealed class BattleEnemyTurnHandler
{
    private readonly IReadOnlyList<(BattleUnit Unit, PartyMember Member)> playerParty;
    private readonly IReadOnlyDictionary<EnemyController, BattleUnit> enemyUnits;
    private readonly List<(EnemyController Enemy, EnemyIntent Intent)> enemyIntents;
    private readonly List<EnemyIntent> intentBuffer = new();
    private readonly DebuffSettingsData debuffSettings;
    private readonly Func<BattleState> getState;
    private readonly Func<EnemyController, bool> syncAndCheckBattleEnd;

    public bool NeedsIntentRefresh { get; private set; }

    private BattleState State => getState();

    public BattleEnemyTurnHandler(IReadOnlyList<(BattleUnit Unit, PartyMember Member)> playerParty, IReadOnlyDictionary<EnemyController, BattleUnit> enemyUnits, List<(EnemyController Enemy, EnemyIntent Intent)> enemyIntents, DebuffSettingsData debuffSettings, Func<BattleState> getState, Func<EnemyController, bool> syncAndCheckBattleEnd)
    {
        this.playerParty = playerParty;
        this.enemyUnits = enemyUnits;
        this.enemyIntents = enemyIntents;
        this.debuffSettings = debuffSettings;
        this.getState = getState;
        this.syncAndCheckBattleEnd = syncAndCheckBattleEnd;
    }

    public bool PrepareEnemyIntents(IReadOnlyList<EnemyController> enemies)
    {
        enemyIntents.Clear();

        foreach (EnemyController enemy in enemies)
        {
            if (enemyUnits[enemy].IsDead)
            {
                continue;
            }

            if (enemy == null)
            {
                Debug.LogError("생존한 적의 오브젝트가 존재하지 않습니다.");
                return false;
            }

            if (!TryReadEnemyIntents(enemy, intentBuffer))
            {
                enemy.ClearIntent();
                enemyIntents.Clear();
                return false;
            }

            foreach (EnemyIntent intent in intentBuffer)
            {
                enemyIntents.Add((enemy, intent));
            }

            enemy.ShowIntents(intentBuffer);
        }

        NeedsIntentRefresh = false;
        return true;
    }

    private bool TryReadEnemyIntents(EnemyController enemy, List<EnemyIntent> intents)
    {
        if (!enemy.TryGetIntents(enemy.TurnNumber, intents) || intents.Count == 0)
        {
            Debug.LogError($"적 행동 목록 조회 실패 ({enemy.name}, {enemy.TurnNumber}턴). 패턴의 Turn Actions와 대상 유형을 확인하세요.");
            return false;
        }

        for (int i = 0; i < intents.Count; i++)
        {
            EnemyIntent intent = intents[i];

            if (intent.actionId != intents[0].actionId || !IsValidEnemyIntent(intent))
            {
                Debug.LogError($"유효하지 않거나 지원하지 않는 적 행동 ({enemy.name}, {enemy.TurnNumber}턴, {i + 1}번째, {intent.type})");
                return false;
            }

            if (TargetsPlayer(intent) && intent.targetType != EnemyTargetType.All)
            {
                BattleUnit target = BattleTargetResolver.GetLivingPlayer(playerParty, intent.targetType);

                if (target == null)
                {
                    Debug.LogError($"적 공격 대상 지정 실패 ({enemy.name}, {intent.targetType})");
                    return false;
                }

                intent.targetId = target.Id;
                intents[i] = intent;
            }
        }

        return true;
    }

    public void HandleIntentRefreshRequested(EnemyController enemy)
    {
        if (State != BattleState.PlayerTurn || enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit unit) || unit.IsDead)
        {
            return;
        }

        int index = enemyIntents.FindIndex(entry => entry.Enemy == enemy);

        if (index < 0 || !TryReadEnemyIntents(enemy, intentBuffer))
        {
            enemy.ClearIntent();
            NeedsIntentRefresh = true;
            return;
        }

        int end = index + 1;

        while (end < enemyIntents.Count && enemyIntents[end].Enemy == enemy)
        {
            end++;
        }

        enemyIntents.RemoveRange(index, end - index);

        foreach (EnemyIntent intent in intentBuffer)
        {
            enemyIntents.Insert(index++, (enemy, intent));
        }

        enemy.ShowIntents(intentBuffer);
    }

    private static bool TargetsPlayer(EnemyIntent intent)
    {
        return intent.type == EnemyActionType.Attack || intent.type == EnemyActionType.Debuff;
    }

    private bool IsValidEnemyIntent(EnemyIntent intent)
    {
        if (intent.value < 0f || float.IsNaN(intent.value) || float.IsInfinity(intent.value))
        {
            return false;
        }

        if (TargetsPlayer(intent) && intent.targetType != EnemyTargetType.Front && intent.targetType != EnemyTargetType.Rear && intent.targetType != EnemyTargetType.All)
        {
            return false;
        }

        switch (intent.type)
        {
            case EnemyActionType.Attack:
                return intent.count > 0;

            case EnemyActionType.Debuff:
                if (intent.debuffType != DebuffType.Vulnerable && intent.debuffType != DebuffType.Weak)
                {
                    return false;
                }

                if (intent.count != 1 || intent.value < 1f || (double)intent.value > int.MaxValue || intent.value % 1f != 0f)
                {
                    return false;
                }

                if (debuffSettings == null)
                {
                    Debug.LogError("BattleController의 Debuff Settings에 디버프 설정 에셋을 연결하세요.");
                    return false;
                }

                return true;

            case EnemyActionType.Defend:
            case EnemyActionType.Buff:
            case EnemyActionType.Stunned:
                return true;

            default:
                return false;
        }
    }

    public async UniTask<bool> ExecuteAsync(CancellationToken ctk)
    {
        int index = 0;

        while (index < enemyIntents.Count)
        {
            if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn)
            {
                return false;
            }

            EnemyController enemy = enemyIntents[index].Enemy;
            intentBuffer.Clear();

            while (index < enemyIntents.Count && enemyIntents[index].Enemy == enemy)
            {
                intentBuffer.Add(enemyIntents[index].Intent);
                index++;
            }

            if (enemy == null || enemyUnits[enemy].IsDead)
            {
                continue;
            }

            if (!await ExecuteEnemyTurn(enemy, enemyUnits[enemy], intentBuffer, ctk))
            {
                return false;
            }
        }

        return true;
    }

    private async UniTask<bool> ExecuteEnemyTurn(EnemyController enemy, BattleUnit source, List<EnemyIntent> intents, CancellationToken ctk)
    {
        source.ResetBlock();

        for (int i = 0; i < intents.Count; i++)
        {
            if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn || enemy == null || source.IsDead)
            {
                return false;
            }

            EnemyIntent intent = intents[i];
            BattleUnit target = null;

            if (TargetsPlayer(intent) && intent.targetType != EnemyTargetType.All)
            {
                target = BattleTargetResolver.GetLivingPlayerById(playerParty, intent.targetId);

                if (target == null)
                {
                    target = BattleTargetResolver.GetLivingPlayer(playerParty, intent.targetType);

                    if (target == null)
                    {
                        Debug.LogError($"적 공격 대상 재지정 실패 ({enemy.name})");
                        return false;
                    }

                    RetargetEnemyIntents(enemy, intents, i, target.Id);
                    intent = intents[i];
                }
            }

            bool success = await ExecuteEnemyAction(intent, source, target, ctk);

            if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn || enemy == null)
            {
                return false;
            }

            if (syncAndCheckBattleEnd(enemy))
            {
                return false;
            }

            if (!success)
            {
                Debug.LogError($"적 행동 실행 실패 ({enemy.name}, {i + 1}번째, {intent.type})");
                return false;
            }
        }

        if (!enemy.CompleteAction(intents[0].actionId))
        {
            Debug.LogError($"적 행동 완료 처리 실패 ({enemy.name})");
            return false;
        }

        enemy.ClearIntent();
        return true;
    }

    private void RetargetEnemyIntents(EnemyController enemy, List<EnemyIntent> intents, int startIndex, int targetId)
    {
        for (int i = startIndex; i < intents.Count; i++)
        {
            EnemyIntent intent = intents[i];

            if (TargetsPlayer(intent) && intent.targetType == intents[startIndex].targetType)
            {
                intent.targetId = targetId;
                intents[i] = intent;
            }
        }

        enemy.ShowIntents(intents.GetRange(startIndex, intents.Count - startIndex));
    }

    private async UniTask<bool> ExecuteEnemyAction(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk)
    {
        if (!TargetsPlayer(intent) || intent.targetType != EnemyTargetType.All)
        {
            return await EnemyActionExecutor.Execute(intent, source, target, ctk);
        }

        foreach (var player in playerParty)
        {
            if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn)
            {
                return false;
            }

            if (player.Unit.IsDead)
            {
                continue;
            }

            intent.targetId = player.Unit.Id;

            if (!await EnemyActionExecutor.Execute(intent, source, player.Unit, ctk))
            {
                return false;
            }
        }

        return true;
    }
}
