using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Enemy/Enemy Base Data")]
public class EnemyBaseData : ScriptableObject
{
    [Min(1f)] public float maxHp;
    public float damageTakenMultiplier = 1f;
}
