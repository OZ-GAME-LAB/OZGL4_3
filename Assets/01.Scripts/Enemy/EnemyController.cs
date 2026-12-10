using UnityEngine;

public interface IDamageReceiver
{
    void TakeDamage(float damage);
}

public class EnemyController : MonoBehaviour, IDamageReceiver
{
    private EnemyStats stats;

    private void Awake()
    {
        stats = new EnemyStats();
    }

    public void TakeDamage(float damage)
    {
        stats.TakeDamage(damage);
    }
}
