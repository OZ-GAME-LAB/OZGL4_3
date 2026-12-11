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

    private float nowHp;
    private float nowBlock;

    public event Action<float, float, float> OnHealthChanged;

    public float NowHp => nowHp;
    public float NowBlock => nowBlock;
    public float AttackBonus { get; private set; }
    public float MaxHp => GetStats(EnemyStatId.MaxHp);

    public bool IsDead => nowHp <= 0f;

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

    public void TakeDamage(float damage)
    {
        if (IsDead || damage < 0f)
            return;

        damage *= GetStats(EnemyStatId.DamageTakenMultiplier);

        if (nowBlock > 0)
        {
            if (nowBlock >= damage)
            {
                nowBlock -= damage;
                damage = 0f;
            }
            else
            {
                damage -= nowBlock;
                nowBlock = 0f;
            }
        }

        nowHp -= damage;

        if (nowHp <= 0)
            nowHp = 0f;

        OnHealthChanged?.Invoke(NowHp, MaxHp, NowBlock);

        Debug.Log($"남은 체력 : {nowHp}/{MaxHp}");
    }

    public void RestoreHp(float value)
    {
        if (IsDead || value < 0f)
            return;

        nowHp += value;

        if (nowHp >= MaxHp)
            nowHp = MaxHp;

        Debug.Log($"현재 체력 : {nowHp}/{MaxHp}");
    }

    public void GetBlock(float value)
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
}
