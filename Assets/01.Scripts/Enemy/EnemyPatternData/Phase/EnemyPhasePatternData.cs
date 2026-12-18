using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Enemy/Enemy Phase Pattern")]
public class EnemyPhasePatternData : ScriptableObject
{
    public List<EnemyPhaseData> phases = new();

}
