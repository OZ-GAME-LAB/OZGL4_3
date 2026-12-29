using UnityEngine;

public class NormalEnemyController : EnemyController
{
    [SerializeField] private CombatHealthView combatHealthView;

    protected override void Awake()
    {
        base.Awake();
        BindHealthView(combatHealthView);
    }
}
