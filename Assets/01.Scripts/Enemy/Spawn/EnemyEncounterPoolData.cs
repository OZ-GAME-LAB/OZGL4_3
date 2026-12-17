using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Enemy/Enemy Encounter Pool")]
public class EnemyEncounterPoolData : ScriptableObject
{
    public List<EnemyEncounterData> encounters = new();
}
