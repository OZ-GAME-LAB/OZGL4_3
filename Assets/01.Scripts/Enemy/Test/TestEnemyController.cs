using UnityEngine;

namespace EnemyTesting
{
    public class TestEnemyController : EnemyController
    {
        private void Start()
        {
            CombatHealthView healthView = GetComponent<CombatHealthView>();
            if (healthView == null)
                healthView = gameObject.AddComponent<CombatHealthView>();
            healthView.Initialize(intentText != null ? intentText.font : null);
            healthView.TrackEnemy(this);
        }

        public void ResetPattern()
        {
            ResetActionCycle(new[]
            {
                new EnemyIntent(EnemyActionType.Attack, targetId: 0, value: 5),
                new EnemyIntent(EnemyActionType.Defend, targetId: 0, value: 5),
                new EnemyIntent(EnemyActionType.Attack, targetId: 0, value: 1, count: 2),
                new EnemyIntent(EnemyActionType.Buff, targetId: 0, value: 3)
            });
        }
    }
}
