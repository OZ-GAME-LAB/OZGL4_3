using System;

public enum EnemyActionType
{
    Attack,
    Defend,
    Buff,
    Debuff
}

[Serializable]
public class EnemyActionData
{
    public EnemyActionType type;
    public float amount;
}