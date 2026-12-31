using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyGrade
{
    Normal = 0,
    Elite,
    Boss
}

public class EnemyController : MonoBehaviour
{
    [Header("적 데이터")]
    [SerializeField] private EnemyBaseData data;
    [SerializeField] private EnemyPatternData patternData;

    [Header("예고 표시 기능")]
    [SerializeField] private EnemyIntentView intentView;

    [SerializeField] private EnemyPhasePatternData phasePatternData;

    protected EnemyStats stats;
    protected EnemyCombat combat;

    private CombatHealthView boundHealthView;

    public event Action<EnemyController> OnDeathCompleted;
    public event Action<EnemyController> OnIntentRefreshRequested;

    private bool isDeathCompleted;

    public int TurnNumber => combat?.TurnNumber ?? 1;
    public int NowHp => stats?.NowHp ?? 0;
    public int MaxHp => stats?.MaxHp ?? 0;
    public int EnemyBlock => stats?.NowBlock ?? 0;
    public float EnemyAttackBonus => stats?.AttackBonus ?? 0f;

    protected virtual void Awake()
    {
        if (data == null)
        {
            Utils.LogWarning<EnemyController>("EnemyBaseData 연결 안됨");
            return;
        }

        stats = new EnemyStats(data);
        combat = new EnemyCombat(stats);

        ResetPattern();
    }

    public virtual void InitializeAllies(List<EnemyController> allies) 
    {
    
    }

    public void ResetPattern()
    {
        if (combat == null)
        {
            Utils.LogWarning<EnemyController>("EnemyCombat 초기화 확인 필요");
            return;
        }

        if (patternData == null)
        {
            Utils.LogWarning<EnemyController>("패턴 데이터 확인 필요");
            return;
        }

        List<EnemyPhaseData> phases = phasePatternData != null ? phasePatternData.phases : null;

        combat.ResetActionCycle(patternData.actions, phases);

        if (patternData.actions == null || patternData.actions.Count == 0)
            Utils.LogWarning<EnemyController>("적 행동 패턴이 비어있습니다.");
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

        if (!stats.IsDead)
            isDeathCompleted = false;

        if (!wasDead && stats.IsDead)
        {
            ClearIntent();

            // 사망 연출
            Death();
        }
    }
    #endregion

    #region 적 행동

    /// <summary>
    /// 다음 행동 정보 조회 시도
    /// </summary>
    /// <returns></returns>
    public virtual bool TryGetIntents(int turnNumber, List<EnemyIntent> result)
    {
        if (result == null)
            return false;

        if (combat == null)
        {
            result.Clear();
            return false;
        }

        return combat.TryGetIntents(turnNumber, result);
    }

    protected void RequestIntentRefresh()
    {
        OnIntentRefreshRequested?.Invoke(this);
    }

    /// <summary>
    /// 행동 종료 후 호출(패턴 변경)
    /// </summary>
    /// <returns></returns>
    public virtual bool CompleteAction(int actionId)
    {
        return combat != null && combat.CompleteAction(actionId);
    }
    #endregion

    /// <summary>
    /// 예고 표시
    /// </summary>
    /// <param name="intents"> 다음 행동 리스트 </param>
    public void ShowIntents(List<EnemyIntent> intents)
    {
        if (stats == null || stats.IsDead)
        {
            ClearIntent();
            return;
        }

        intentView?.Show(intents);
    }

    public void ClearIntent()
    {
        intentView?.Clear();
    }

    protected void BindHealthView(CombatHealthView view)
    {
        if (stats == null)
            return;

        if (boundHealthView != null)
            stats.OnHealthChanged -= boundHealthView.ShowHealth;

        boundHealthView = view;

        if (boundHealthView == null)
            return;

        stats.OnHealthChanged += boundHealthView.ShowHealth;

        boundHealthView.ShowHealth(stats.NowHp, stats.MaxHp, stats.NowBlock);
    }

    public void Death()
    {
        if (stats == null || !stats.IsDead || isDeathCompleted)
            return;

        isDeathCompleted = true;
        OnDeathCompleted?.Invoke(this);

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public void ApplyStun()
    {
        if (combat == null || !combat.ApplyStun())
            return;

        OnIntentRefreshRequested?.Invoke(this);
    }

    /// <summary>
    /// 페이즈 전환 체크(체력 변화 후 호출)
    /// </summary>
    public void RefreshPhase()
    {
        if (combat == null || !combat.TryChangePhase())
            return;

        OnIntentRefreshRequested?.Invoke(this);
    }

    public EnemyTargetType GetTargetType()
    {
        return combat != null ? combat.GetTargetType() : EnemyTargetType.Front;
    }

    public void RegisterIntentTarget(BattleUnit target)
    {
        intentView?.RegisterTargets(target);
    }

    public void ResetIntentTargets()
    {
        intentView?.Clear();
        intentView?.ClearTargets();
    }

    protected virtual void OnDestroy()
    {
        if (stats != null && boundHealthView != null)
            stats.OnHealthChanged -= boundHealthView.ShowHealth;
    }

    #region 피해 적용(사용X)
    //public void ApplyHit(float value)
    //{
    //    TakeDamage(value);
    //}

    //public void TakeDamage(float damage)
    //{
    //    if (stats == null)
    //        return;

    //    stats.TakeDamage(damage);

    //    if (stats.IsDead && intentText != null)
    //        intentText.text = "";
    //}
    #endregion
}
