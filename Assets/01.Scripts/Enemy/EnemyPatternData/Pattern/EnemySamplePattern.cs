using System;

public readonly struct Step
{
    public readonly EnemyActionType Type;
    public readonly int Amount;
    public readonly int HitCount;

    public Step(EnemyActionType type, int amount, int hitCount = 0)
    {
        Type = type;
        Amount = amount;
        HitCount = hitCount;
    }

    public string Describe()
    {
        switch (Type)
        {
            case EnemyActionType.Attack:
                return HitCount == 1 ? $"Deal {Amount} damage" : $"Deal {Amount} damage x{HitCount}";
            case EnemyActionType.Defend:
                return $"Gain {Amount} Block";
            case EnemyActionType.Buff:
                return $"Gain {Amount} Attack";
            default:
                return "";
        }
    }
}

public class EnemySamplePattern
{
    

    private static readonly Step[] Steps =
    {
        SingleAttackPattern.Action,
        GainBlockPattern.Action,
        DoubleAttackPattern.Action,
        RaiseAttackPattern.Action
    };

    public int TurnNumber { get; private set; } = 1;
    public int TargetHp { get; private set; }
    public int EnemyBlock { get; private set; }
    public int EnemyAttackBonus { get; private set; }

    public EnemySamplePattern(int targetHp)
    {
        TargetHp = Math.Max(1, targetHp);
    }

    public Step GetIntent()
    {
        Step step = Steps[(TurnNumber - 1) % Steps.Length];
        return step.Type == EnemyActionType.Attack
            ? new Step(step.Type, step.Amount + EnemyAttackBonus, step.HitCount)
            : step;
    }

    public Step EndTurn()
    {
        // The player's turn has ended; expire the previous enemy turn's block.
        EnemyBlock = 0;
        Step step = GetIntent();

        switch (step.Type)
        {
            case EnemyActionType.Attack:
                for (int hit = 0; hit < step.HitCount; hit++)
                    TargetHp = Math.Max(0, TargetHp - step.Amount);
                break;
            case EnemyActionType.Defend:
                EnemyBlock += step.Amount;
                break;
            case EnemyActionType.Buff:
                EnemyAttackBonus += step.Amount;
                break;
        }

        TurnNumber++;
        return step;
    }
}
