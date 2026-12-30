using UnityEngine;

public class Boss_TavernEnforcer : EnemyController
{
    [SerializeField] private CombatHealthView combatHealthView;

    protected override void Awake()
    {
        base.Awake();
        BindHealthView(combatHealthView);
    }
}
