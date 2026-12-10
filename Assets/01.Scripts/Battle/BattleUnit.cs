using System;

public class BattleUnit
{
    public int Id { get; }
    public int MaxHP { get; }
    public int CurrentHP { get; private set; }
    public int Block { get; private set; }
    public bool IsDead => CurrentHP <= 0;

    public BattleUnit(int id, int maxHP)
    {
        Id = id;
        MaxHP = maxHP;
        CurrentHP = maxHP;
        Block = 0;
    }

    public int TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
        {
            return 0;
        }

        int blockedDamage = Math.Min(Block, damage);
        Block -= blockedDamage;

        int actualDamage = Math.Min(CurrentHP, damage - blockedDamage);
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
}