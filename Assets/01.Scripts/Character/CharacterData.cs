using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Character")]
public class CharacterData : ScriptableObject
{
    public string characterName;
    public int maxHp;
    public List<SkillData> startingSkills;   // 2~3개
    public Sprite portrait;

}
