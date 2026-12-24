using System;
using UnityEngine;

public class BattleUnit
{
    public int Id { get; }
    public int MaxHP { get; }
    public int CurrentHP { get; private set; }
    public float AttackBonus { get; private set; }
    public float DamageTakenMultiplier { get; private set; }
    public int Block { get; private set; }
    public bool IsDead => CurrentHP <= 0;
    public int VulnerableTurns { get; private set; }
    public int WeakTurns { get; private set; }

    private DebuffSettingsData debuffSettings;
    private bool vulnerableJustApplied;

    public BattleUnit(int id, int maxHP) : this(id, maxHP, maxHP, 0, 0f, 1f)
    {
    }

    public BattleUnit(int id, int maxHP, int currentHP, int block, float attackBonus, float damageTakenMultiplier)
    {
        Id = id;
        MaxHP = maxHP;
        CurrentHP = Math.Max(0, Math.Min(currentHP, maxHP));
        Block = Math.Max(0, block);
        AttackBonus = Math.Max(0f, attackBonus);
        DamageTakenMultiplier = Math.Max(0f, damageTakenMultiplier);
    }

    public void InitializeDebuffs(DebuffSettingsData settings)
    {
        debuffSettings = settings;
        ClearDebuffs();
    }

    public void ClearDebuffs()
    {
        vulnerableJustApplied = false;
        VulnerableTurns = 0;
        WeakTurns = 0;
    }

    public bool TryApplyDebuff(DebuffType type, int duration)
    {
        if (IsDead || debuffSettings == null || duration <= 0)
        {
            return false;
        }

        switch (type)
        {
            case DebuffType.Vulnerable:
                if (VulnerableTurns == 0)
                {
                    vulnerableJustApplied = true;
                }

                VulnerableTurns = (int)Math.Min(int.MaxValue, (long)VulnerableTurns + duration);
                return true;

            case DebuffType.Weak:
                WeakTurns = (int)Math.Min(int.MaxValue, (long)WeakTurns + duration);
                return true;

            default:
                return false;
        }
    }

    public void EndPlayerTurnDebuffs()
    {
        if (WeakTurns > 0)
        {
            WeakTurns--;
        }
    }

    public void EndEnemyTurnDebuffs()
    {
        if (vulnerableJustApplied)
        {
            vulnerableJustApplied = false;
            return;
        }

        if (VulnerableTurns > 0)
        {
            VulnerableTurns--;
        }
    }

    public int GetAttackDamage(int damage)
    {
        if (damage <= 0 || IsDead)
        {
            return 0;
        }

        if (WeakTurns == 0)
        {
            return damage;
        }

        float multiplier = 1f - Mathf.Clamp(debuffSettings.weakDamageDecreasePercent, 0f, 100f) / 100f;

        return Mathf.RoundToInt(damage * multiplier);
    }

    public int TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
        {
            return 0;
        }

        float multiplier = DamageTakenMultiplier;

        if (VulnerableTurns > 0)
        {
            multiplier *= 1f + Mathf.Max(0f, debuffSettings.vulnerableDamageIncreasePercent) / 100f;
        }

        int appliedDamage = Mathf.Max(0, Mathf.RoundToInt(damage * multiplier));

        int blockedDamage = Math.Min(Block, appliedDamage);
        Block -= blockedDamage;

        int actualDamage = Math.Min(CurrentHP, appliedDamage - blockedDamage);
        CurrentHP -= actualDamage;

        if (IsDead)
        {
            ClearDebuffs();
        }

        return actualDamage;
    }

    public void AddBlock(int amount)
    {
        if (IsDead || amount <= 0)
        {
            return;
        }

        Block += amount;
    }

    public void ResetBlock()
    {
        Block = 0;
    }

    public void AddAttackBonus(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        AttackBonus += amount;
    }

    public void ResetAttackBonus()
    {
        AttackBonus = 0f;
    }

    public void SetDamageTakenMultiplier(float multiplier)
    {
        DamageTakenMultiplier = Math.Max(0f, multiplier);
    }
}