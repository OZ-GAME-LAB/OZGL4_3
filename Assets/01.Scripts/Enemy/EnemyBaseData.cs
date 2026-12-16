using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Enemy/Enemy Base Data")]
public class EnemyBaseData : ScriptableObject
{
    [Min(1)] public int maxHp;
    public float damageTakenMultiplier = 1f;
}
