using System;
using UnityEngine;

[Serializable]
public class EnemyPhaseData 
{
    [Range(0f, 1f)]
    public float hpThreshold;

    public bool stunOnTransition;

    public EnemyPatternData pattern;

    public bool firstTurnOnlyOnce;
}
