using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CharacterView : MonoBehaviour
{
    [SerializeField] SpriteRenderer portrait;
    [SerializeField] TMP_Text hpText;
    [SerializeField] PartyPanelView skillPanel;

    public void SetPortrait(Sprite sprite)
    {
        if (portrait != null) portrait.sprite = sprite;
    }

    public void SetHp(int currentHp, int maxHp)
    {
        if (hpText != null) hpText.text = HpText.Format(currentHp, maxHp);
    }

    // 전투는 이 한 줄만 호출하면 HP와 스킬 패널이 함께 갱신됩니다.
    public void Refresh(CharacterData data, int currentHp, IReadOnlyList<SkillSlot> slots)
    {
        SetHp(currentHp, data.maxHp);
        if (skillPanel != null) skillPanel.Show(data, currentHp, slots);
    }
}
