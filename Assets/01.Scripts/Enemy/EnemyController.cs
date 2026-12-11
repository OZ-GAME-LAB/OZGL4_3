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
    public float NowHp => stats?.NowHp ?? 0f;
    public float MaxHp => stats?.MaxHp ?? 0f;
    public float EnemyBlock => stats?.NowBlock ?? 0f;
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

    /// <summary>
    /// 행동 실행
    /// </summary>
    /// <param name="intent"> 행동 </param>
    /// <param name="applyHit"> 피해 적용 함수 </param>
    /// <returns></returns>
    public bool ExecuteNextAction(EnemyIntent intent, IDamageReceiver target)
    {
        return combat != null && combat.ExecuteNextAction(intent, target);
    }
    #endregion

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

    protected void ResetActionCycle(IEnumerable<EnemyIntent> actions)
    {
        combat?.ResetActionCycle(actions);
    }

    public bool ExecuteIntent(EnemyIntent intent, IDamageReceiver target)
    {
        return ExecuteNextAction(intent, target);
    }    
}
