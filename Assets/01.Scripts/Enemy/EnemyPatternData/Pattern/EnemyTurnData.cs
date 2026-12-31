using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EnemyTurnData
{
    public List<EnemyIntent> turnActions = new();

    [Min(0)]
    public int chargeBreakDamage;
}
