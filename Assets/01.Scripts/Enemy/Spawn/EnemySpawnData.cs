using UnityEngine;

[System.Serializable]
public struct EnemySpawnData
{
    public EnemyController prefab;

    [Min(0)]
    public int posIndex;
}
