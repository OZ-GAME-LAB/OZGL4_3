using System;
using UnityEngine;

public class BattleController : MonoBehaviour
{
    public BattleState State { get; private set; } = BattleState.None;

    public event Action<BattleResult> BattleEnded;

    /*
    public void Initialize(BattleSetup setup)
    {
        // 전투 데이터 초기화 및 첫 플레이어 턴 시작
    }
    */

    public bool TryUseSkill(int dieId, int slotId)
    {
        // 주사위 및 스킬 검증, 스킬 효과 적용
        return false;
    }

    public void EndPlayerTurn()
    {
        // 플레이어 턴 종료 및 적 턴 시작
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