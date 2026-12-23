using System;
using UnityEngine;
public enum SkillEffectType { Attack, Defense, Heal, AttackBoost }


[Serializable]
public class SkillEffect
{
    public SkillEffectType type;
    public int value;          // 피해량 또는 방어도
}

[CreateAssetMenu(menuName = "Game/Skill")]
public class SkillData : ScriptableObject
{
    public string skillName;
    [Tooltip("0이면 아무 눈금이나 가능(기본기)")]
    [Range(0, 6)] public int requiredFace;
    public SkillEffect effect;
}

