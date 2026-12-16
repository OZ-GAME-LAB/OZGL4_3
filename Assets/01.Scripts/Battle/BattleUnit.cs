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

    public int TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
        {
            return 0;
        }

        int appliedDamage = Mathf.Max(0, Mathf.RoundToInt(damage * DamageTakenMultiplier));

        int blockedDamage = Math.Min(Block, appliedDamage);
        Block -= blockedDamage;

        int actualDamage = Math.Min(CurrentHP, appliedDamage - blockedDamage);
        CurrentHP -= actualDamage;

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