using System;
using UnityEngine;

public enum SkillEffectType { Attack, Defense, Heal, AttackBoost, Mark }

[Serializable]
public class SkillEffect
{
    public SkillEffectType type;
    public int value;            // Attack/Defense/Heal: 수치, AttackBoost: 보너스, Mark: 지속 턴 수
    public bool doubleIfMarked;  // Attack 전용: 표식이 있는 대상에게 2배
}


[CreateAssetMenu(menuName = "Game/Skill")]
public class SkillData : ScriptableObject
{
    public string skillName;
    [Tooltip("0이면 아무 눈금이나 가능(기본기)")]
    [Range(0, 6)] public int requiredFace;
    public SkillEffect effect;
}

