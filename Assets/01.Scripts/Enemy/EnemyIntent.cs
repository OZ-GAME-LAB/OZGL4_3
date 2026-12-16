[System.Serializable]
public struct EnemyIntent
{
    public EnemyActionType type;
    public int targetId;
    public float value;
    public int count;
    public int actionId;

    public EnemyIntent(EnemyActionType type, int targetId, float value, int count = 1)
    {
        this.type = type;
        this.targetId = targetId;
        this.value = value;
        this.count = count;
        actionId = 0;
    }
}
