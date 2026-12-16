using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Data/Enemy/Enemy Encounter")]
public class EnemyEncounterData : ScriptableObject
{
    public List<EnemySpawnData> enemySpawnDatas = new();
}
