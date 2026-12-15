using UnityEngine;

public class CharacterSelector : MonoBehaviour
{
    [SerializeField] CharacterData defaultCharacter;

    // 임시 스텁: 파티 확인 패널이 완성되면 확정된 캐릭터를 반환하도록 교체
    public CharacterData GetSelectedCharacter() => defaultCharacter;
}
