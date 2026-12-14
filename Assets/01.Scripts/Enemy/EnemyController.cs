using System.Collections.Generic;
using TMPro;
using UnityEngine;

public interface IDamageReceiver
{
    void TakeDamage(float damage);
}

public class EnemyController : MonoBehaviour, IDamageReceiver
{
    [SerializeField] private EnemyBaseData data;
    [SerializeField] private EnemyPatternData patternData;
    [SerializeField] protected TextMeshPro intentText;

    protected EnemyStats stats;
    protected EnemyCombat combat;

    public int TurnNumber => combat?.TurnNumber ?? 1;
    public int NowHp => stats?.NowHp ?? 0;
    public int MaxHp => stats?.MaxHp ?? 0;
    public int EnemyBlock => stats?.NowBlock ?? 0;
    public float EnemyAttackBonus => stats?.AttackBonus ?? 0f;


    protected virtual void Awake()
    {
        if (intentText != null)
            intentText.text = "";

        if (data == null)
        {
            Debug.LogWarning("EnemyBaseData 연결 안됨");
            return;
        }

        stats = new EnemyStats(data);
        combat = new EnemyCombat(stats);
    }

    /// <summary>
    /// 패턴 초기화
    /// </summary>
    /// <param name="actions"> 패턴 목록 </param>
    public void InitializePattern(List<EnemyIntent> actions)
    {
        combat?.ResetActionCycle(actions);
    }

    #region 초기값 반환 및 적용
    /// <summary>
    /// 적 초기값 BattleUnit에 넘겨주기
    /// </summary>
    /// <returns></returns>
    public EnemyUnitState GetUnitData()
    {
        return stats != null ? stats.GetUnitData() : default;
    }

    /// <summary>
    /// BattleUnit 변경사항 적용
    /// </summary>
    /// <param name="state"></param>
    public void ApplyUnitState(EnemyUnitState state)
    {
        if (stats == null)
            return;

        bool wasDead = stats.IsDead;

        stats.ApplyUnitState(state);

        if (!wasDead && stats.IsDead)
        {
            if (intentText != null)
                intentText.text = "";

            // 사망 판정 구역
        }
    }
    #endregion

    #region 적 행동
    /// <summary>
    /// 다음 행동 정보 조회
    /// </summary>
    /// <param name="turnNumber"></param>
    /// <param name="targetId"></param>
    /// <returns></returns>
    public virtual EnemyIntent GetIntent(int turnNumber, int targetId)
    {
        return combat != null ? combat.GetIntent(turnNumber, targetId) : default;
    }

    /// <summary>
    /// 행동 종료 후 호출(패턴 변경)
    /// </summary>
    /// <returns></returns>
    public bool CompleteAction()
    {
        return combat != null && combat.CompleteAction();
    }
    #endregion

    /// <summary>
    /// 예고 표시
    /// </summary>
    /// <param name="intent"> 다음 행동 </param>
    public void ShowIntent(EnemyIntent intent)
    {
        if (intentText == null)
            return;

        if (stats == null || stats.IsDead)
        {
            intentText.text = "";
            return;
        }
        
        switch(intent.type)
        {
            case EnemyActionType.Attack:
                intentText.text = intent.count <= 1 ? $"대상 {intent.targetId}: 피해 {intent.value}" : $"대상 {intent.targetId}: 피해 {intent.value}×{intent.count}";
                break;
            case EnemyActionType.Defend:
                intentText.text = $"방어도 {intent.value}";
                break;
            case EnemyActionType.Buff:
                intentText.text = $"피해 증가 {intent.value}";
                break;
                // 추 후 디버프 추가 예정
            default:
                intentText.text = "";
                break;
        }
    }

    ///// <summary>
    ///// 행동 실행
    ///// </summary>
    ///// <param name="intent"> 행동 </param>
    ///// <param name="applyHit"> 피해 적용 함수 </param>
    ///// <returns></returns>
    //public bool ExecuteNextAction(EnemyIntent intent, IDamageReceiver target)
    //{
    //    return combat != null && combat.ExecuteNextAction(intent, target);
    //}

    #region 피해 적용
    public void ApplyHit(float value)
    {
        TakeDamage(value);
    }

    public void TakeDamage(float damage)
    {
        if (stats == null)
            return;

        stats.TakeDamage(damage);

        if (stats.IsDead && intentText != null)
            intentText.text = "";
    }
    #endregion
}
