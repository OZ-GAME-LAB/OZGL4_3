public struct EnemyIntent
{
    public int targetId;
    public float damage;

    public EnemyIntent(int targetId, float damage)
    {
        this.targetId = targetId;
        this.damage = damage;
    }
}
