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

    public event Action<int> DamagePreviewChanged;

    public readonly struct DamagePreview
    {
        public int TargetId { get; }
        public int CurrentHP { get; }
        public int Block { get; }
        public int VulnerableTurns { get; }
        public int WeakTurns { get; }
        public float Multiplier { get; }
        public int DamagePerHit { get; }
        public int BlockedDamage { get; }
        public int HpLoss { get; }

        internal DamagePreview(BattleUnit unit, float multiplier, int damagePerHit, int hitCount)
        {
            TargetId = unit.Id;
            CurrentHP = unit.CurrentHP;
            Block = unit.Block;
            VulnerableTurns = unit.VulnerableTurns;
            WeakTurns = unit.WeakTurns;
            Multiplier = multiplier;
            DamagePerHit = damagePerHit;

            long total = (long)damagePerHit * hitCount;
            BlockedDamage = (int)Math.Min(Block, total);
            HpLoss = (int)Math.Min(CurrentHP, total - BlockedDamage);
        }
    }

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
        if (VulnerableTurns == 0 && WeakTurns == 0)
        {
            return;
        }

        ResetDebuffState();
        DamagePreviewChanged?.Invoke(Id);
    }

    private void ResetDebuffState()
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

                if (VulnerableTurns < int.MaxValue)
                {
                    VulnerableTurns = (int)Math.Min(int.MaxValue, (long)VulnerableTurns + duration);
                    DamagePreviewChanged?.Invoke(Id);
                }

                return true;

            case DebuffType.Weak:
                if (WeakTurns < int.MaxValue)
                {
                    WeakTurns = (int)Math.Min(int.MaxValue, (long)WeakTurns + duration);
                    DamagePreviewChanged?.Invoke(Id);
                }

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
            DamagePreviewChanged?.Invoke(Id);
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
            DamagePreviewChanged?.Invoke(Id);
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

    public DamagePreview PreviewDamage(int damage, int hitCount = 1)
    {
        float multiplier = DamageTakenMultiplier;

        if (VulnerableTurns > 0)
        {
            multiplier *= 1f + Mathf.Max(0f, debuffSettings.vulnerableDamageIncreasePercent) / 100f;
        }

        int perHit = 0;

        if (!IsDead && damage > 0 && hitCount > 0)
        {
            perHit = Mathf.Max(0, Mathf.RoundToInt(damage * multiplier));
        }

        return new DamagePreview(this, multiplier, perHit, Math.Max(0, hitCount));
    }

    public int TakeDamage(int damage)
    {
        DamagePreview preview = PreviewDamage(damage);

        if (preview.BlockedDamage == 0 && preview.HpLoss == 0)
        {
            return 0;
        }

        Block -= preview.BlockedDamage;
        CurrentHP -= preview.HpLoss;

        if (IsDead)
        {
            ResetDebuffState();
        }

        DamagePreviewChanged?.Invoke(Id);
        return preview.HpLoss;
    }

    public bool TryHeal(int amount)
    {
        if (IsDead || amount <= 0 || CurrentHP >= MaxHP)
        {
            return false;
        }

        CurrentHP += Math.Min(amount, MaxHP - CurrentHP);
        DamagePreviewChanged?.Invoke(Id);
        return true;
    }

    public void AddBlock(int amount)
    {
        if (IsDead || amount <= 0)
        {
            return;
        }

        Block += amount;
        DamagePreviewChanged?.Invoke(Id);
    }

    public void ResetBlock()
    {
        if (Block == 0)
        {
            return;
        }

        Block = 0;
        DamagePreviewChanged?.Invoke(Id);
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
        float next = Math.Max(0f, multiplier);

        if (DamageTakenMultiplier == next)
        {
            return;
        }

        DamageTakenMultiplier = next;
        DamagePreviewChanged?.Invoke(Id);
    }
}