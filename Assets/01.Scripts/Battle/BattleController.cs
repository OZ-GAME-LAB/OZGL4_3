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
        // 전투 데이터 초기화 및 첫 플레이어 턴 시작
    }
    */

    private void InitializeBattle(BattleUnit player, BattleUnit enemy)
    {
        if (player == null || enemy == null || player.IsDead || enemy.IsDead)
        {
            Debug.LogError("Invalid battle units.");
            return;
        }

        State = BattleState.Initializing;

        playerUnit = player;
        enemyUnit = enemy;

        turnNumber = 0;

        StartPlayerTurn();
    }

    private void StartPlayerTurn()
    {
        turnNumber++;

        playerUnit.ResetBlock();

        // 적 행동 예고
        // 아군 버프 및 디버프 갱신
        // 스킬 사용 횟수 초기화
        // 주사위 생성

        State = BattleState.PlayerTurn;
    }

    public bool TryUseSkill(int dieId, int slotId)
    {
        if (State != BattleState.PlayerTurn)
        {
            return false;
        }

        // 주사위 및 스킬 검증, 스킬 효과 적용

        return false;
    }

    public void EndPlayerTurn()
    {
        if (State != BattleState.PlayerTurn)
        {
            return;
        }

        // 남은 주사위 정리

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
        // 예고된 적 행동 실행
        // 모든 적 행동 완료 후 EndEnemyTurn 호출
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
        BattleEnded?.Invoke(result);
    }
}