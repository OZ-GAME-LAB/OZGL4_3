using UnityEngine;

public class EnemyStats
{
    private float maxHp;
    private float nowHp;

    public void TakeDamage(float damage)
    {
        nowHp -= damage;

        if (nowHp <= 0)
            nowHp = 0;
    }
}
