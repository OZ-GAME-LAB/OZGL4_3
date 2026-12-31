using UnityEngine;

public enum ItemEffectType
{
    None,
    ModifyAllFaces,
    // 현재 남아 있는 모든 주사위 눈금을 _effectValue 만큼 증강
    
    RerollAll,
    // 현재 남아있는 주사위를 모두 다시 굴림

    AddDice,
    // 턴 중 주사위 한개 추가
    
    ModifySelectedFace,

    RerollSelected,

    SetSelectedFace,

    FlipSelectedFace,

    // 아이템 효과는 지속적으로 추가 할 예정
}
