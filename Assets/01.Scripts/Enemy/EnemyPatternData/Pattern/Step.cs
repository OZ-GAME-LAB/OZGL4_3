public readonly struct Step
{
    public readonly EnemyActionType actionType;
    public readonly int value;
    public readonly int count;

    public Step(EnemyActionType type, int value, int count = 0)
    {
        actionType = type;
        this.value = value;
        this.count = count;
    }

    public string Describe()
    {
        switch (actionType)
        {
            case EnemyActionType.Attack:
                return count == 1 ? $"Deal {value} damage" : $"Deal {value}x{count} damage";
            case EnemyActionType.Defend:
                return $"Gain {value} Block";
            case EnemyActionType.Buff:
                return $"Gain {value} Attack";
            default:
                return "";
        }
    }
}

