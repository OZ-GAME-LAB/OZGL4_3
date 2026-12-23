using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Data/Enemy/Enemy Pattern Data")]
public class EnemyPatternData : ScriptableObject
{
    public List<EnemyTurnData> actions = new();
}
