using System;
using UnityEngine;

public class BattleController : MonoBehaviour
{
    private BattleUnit playerUnit;
    private BattleUnit enemyUnit;

    private int turnNumber;

    public BattleState State { get; private set; } = BattleState.None;

    public event Action<BattleResult> BattleEnded;

    /*
    public void Initialize(BattleSetup setup)
    {
        // BattleSetup 데이터 유효성 검사
        // 아군과 적의 전투 데이터 생성
        // InitializeBattle() 호출
    }
    */

    private void InitializeBattle(BattleUnit player, BattleUnit enemy)
    {
        if (player == null || enemy == null || player.IsDead || enemy.IsDead)
        {
            Debug.LogError("유효하지 않은 전투 유닛");
            return;
        }

        State = BattleState.Initializing;

        playerUnit = player;
        enemyUnit = enemy;

        turnNumber = 0;

        // ClearDice() 호출하여 이전 전투의 주사위 정리

        StartPlayerTurn();
    }

    private void StartPlayerTurn()
    {
        turnNumber++;

        // GetIntent(turnNumber, playerUnit.Id) 호출
        // 반환된 EnemyIntent 저장
        // ShowIntent() 호출하여 저장된 행동 예고 표시

        playerUnit.ResetBlock();

        // 아군 버프 및 디버프 갱신

        // 각 스킬 슬롯의 ResetForTurn() 호출

        // RollDice(3) 호출하여 주사위 생성

        State = BattleState.PlayerTurn;
    }

    public bool TryUseSkill(int dieId, int slotId)
    {
        if (State != BattleState.PlayerTurn)
        {
            return false;
        }

        // TryGetDie() 호출하여 주사위 유효성 검사
        // 주사위 눈금 확인

        // slotId에 해당하는 스킬 슬롯 확인
        // TryGetEffect() 호출하여 발동 조건 및 사용 가능 여부 검사

        // 반환된 SkillEffect 확인 및 효과 적용
        // 검증 또는 효과 적용 실패 시 false 반환

        // MarkUsed() 호출하여 스킬 사용 기록
        // ConsumeDie(dieId) 호출하여 주사위 소모

        // CheckBattleEnd() 호출하여 승패 확인

        // 모든 처리가 성공하면 true 반환

        return false;
    }

    public void EndPlayerTurn()
    {
        if (State != BattleState.PlayerTurn)
        {
            return;
        }

        // ClearDice() 호출하여 남은 주사위 정리

        if (CheckBattleEnd())
        {
            return;
        }

        StartEnemyTurn();
    }

    private void StartEnemyTurn()
    {
        State = BattleState.EnemyTurn;

        // 적 버프 및 디버프 갱신

        // 저장된 EnemyIntent의 TargetId와 Damage 확인
        // ExecuteEnemyTurn() 호출
    }

    private void ExecuteEnemyTurn(int targetId, int damage)
    {
        if (State != BattleState.EnemyTurn)
        {
            return;
        }

        if (playerUnit.Id != targetId || playerUnit.IsDead || damage < 0)
        {
            Debug.LogWarning("유효하지 않은 적 공격");
        }
        else
        {
            playerUnit.TakeDamage(damage);
        }

        EndEnemyTurn();
    }

    private void EndEnemyTurn()
    {
        if (State != BattleState.EnemyTurn)
        {
            return;
        }

        if (CheckBattleEnd())
        {
            return;
        }

        StartPlayerTurn();
    }

    private bool CheckBattleEnd()
    {
        if (playerUnit.IsDead)
        {
            FinishBattle(BattleResult.Defeat);
            return true;
        }

        if (enemyUnit.IsDead)
        {
            FinishBattle(BattleResult.Victory);
            return true;
        }

        return false;
    }

    private void FinishBattle(BattleResult result)
    {
        if (State != BattleState.PlayerTurn && State != BattleState.EnemyTurn)
        {
            return;
        }

        State = BattleState.Finished;

        // 전투 종료 시 남은 주사위가 있으면 ClearDice() 호출

        BattleEnded?.Invoke(result);
    }
}