using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyStatId
{
    MaxHp,
    DamageTakenMultiplier
}

public class EnemyStats
{
    private readonly Dictionary<EnemyStatId, float> baseStats = new();
    private readonly Dictionary<EnemyStatId, float> currentStats = new();
    private readonly Dictionary<EnemyStatId, float> percentStats = new();

    private int nowHp;
    private int nowBlock;

    public event Action<int, int, int> OnHealthChanged;

    public int NowHp => nowHp;
    public int NowBlock => nowBlock;
    public float AttackBonus { get; private set; }
    public int MaxHp => Mathf.Max(1, Mathf.RoundToInt(GetStats(EnemyStatId.MaxHp)));

    public bool IsDead => nowHp <= 0;

    public EnemyStats(EnemyBaseData data)
    {
        SetBaseStats(EnemyStatId.MaxHp, data.maxHp);
        SetBaseStats(EnemyStatId.DamageTakenMultiplier, data.damageTakenMultiplier);

        SetCurrentStats();
        nowHp = MaxHp;
    }

    public float GetStats(EnemyStatId id)
    {
        if (!currentStats.TryGetValue(id, out float value))
            return 0f;

        // 배율 없으면 1배율
        float multiplier = percentStats.TryGetValue(id, out float percent) ? percent : 1f;

        float result = value * multiplier;

        result = (float)Math.Round(result, 2);

        float min = (id == EnemyStatId.MaxHp) ? 1f : 0f;

        return Mathf.Max(min, result);
    }

    private void SetBaseStats(EnemyStatId id, float value)
    {
        baseStats[id] = value;
    }

    private void SetCurrentStats()
    {
        foreach (var pair in baseStats)
            currentStats[pair.Key] = pair.Value;
    }       

    public EnemyUnitState GetUnitData()
    {
        return new EnemyUnitState
        {
            maxHp = MaxHp,
            nowHp = NowHp,
            block = NowBlock,

            attackBonus = AttackBonus,
            damageTakenMultiplier = GetStats(EnemyStatId.DamageTakenMultiplier)
        };
    }
        
    public void ApplyUnitState(EnemyUnitState state)
    {
        percentStats.Remove(EnemyStatId.MaxHp);
        percentStats.Remove(EnemyStatId.DamageTakenMultiplier);

        currentStats[EnemyStatId.MaxHp] = Mathf.Max(1, state.maxHp);
        currentStats[EnemyStatId.DamageTakenMultiplier] = Mathf.Max(0f, state.damageTakenMultiplier);

        nowHp = Mathf.Clamp(state.nowHp, 0, MaxHp);
        nowBlock = Mathf.Max(0, state.block);
        AttackBonus = Mathf.Max(0f, state.attackBonus);

        OnHealthChanged?.Invoke(NowHp, MaxHp, NowBlock);
    }

    #region 사용하지 않는 함수
    public void TakeDamage(float damage)
    {
        if (IsDead || damage < 0f)
            return;

        int appliedDamage = Mathf.Max(0, Mathf.RoundToInt(damage * GetStats(EnemyStatId.DamageTakenMultiplier)));

        if (nowBlock > 0)
        {
            if (nowBlock >= appliedDamage)
            {
                nowBlock -= appliedDamage;
                appliedDamage = 0;
            }
            else
            {
                appliedDamage -= nowBlock;
                nowBlock = 0;
            }
        }

        nowHp -= appliedDamage;

        if (nowHp <= 0)
            nowHp = 0;

        OnHealthChanged?.Invoke(NowHp, MaxHp, NowBlock);

        Debug.Log($"남은 체력 : {nowHp}/{MaxHp}");
    }


    public void RestoreHp(int value)
    {
        if (IsDead || value < 0f)
            return;

        nowHp += value;

        if (nowHp >= MaxHp)
            nowHp = MaxHp;

        Debug.Log($"현재 체력 : {nowHp}/{MaxHp}");
    }

    public void GetBlock(int value)
    {
        if (value <= 0)
            return;

        nowBlock += value;
    }

    public void AddAttackBonus(float value)
    {
        if (!IsDead && value > 0f)
            AttackBonus += value;
    }

    public void ResetAttackBonus()
    {
        AttackBonus = 0f;
    }

    public void ResetBlock()
    {
        if (nowBlock <= 0)
            return;

        nowBlock = 0;
    }

    #endregion
}
