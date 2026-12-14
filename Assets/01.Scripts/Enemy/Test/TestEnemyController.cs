using UnityEngine;
using System.Collections.Generic;

public class TestEnemyController : EnemyController
{
    [SerializeField] private TMPro.TMP_FontAsset healthFont;

    private void Start()
    {
        CombatHealthView healthView = GetComponent<CombatHealthView>();

        if (healthView == null)
            healthView = gameObject.AddComponent<CombatHealthView>();

        healthView.Initialize(healthFont);

        BindHealthView(healthView);
    }
}
