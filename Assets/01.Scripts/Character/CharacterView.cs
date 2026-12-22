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

    public void Refresh(CharacterData data, int currentHp, IReadOnlyList<SkillSlot> slots)
    {
        if (data == null)
        {
            Debug.LogWarning("CharacterView.Refresh: CharacterData가 비어 있습니다.");
            return;
        }

        SetHp(currentHp, data.maxHp);
        if (skillPanel != null) skillPanel.Show(data, currentHp, slots);
    }
}
