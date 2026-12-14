using UnityEngine;
using System.Collections.Generic;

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
            InitializePattern(new List<EnemyIntent>
            {
                new EnemyIntent(EnemyActionType.Attack, 0, 5),
                new EnemyIntent(EnemyActionType.Defend, 0, 5),
                new EnemyIntent(EnemyActionType.Attack, 0, 1, 2),
                new EnemyIntent(EnemyActionType.Buff, 0, 3)
            });
        }
    }
}
