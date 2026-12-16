using UnityEngine;

// 주사위를 드롭할 수 있는 스킬 슬롯이 구현하는 인터페이스
public interface IDiceDropTarget
{
    // 이 슬롯의 고유 ID 반환 (BattleController.TryUseSkill에 전달)
    int GetSlotId();
}
