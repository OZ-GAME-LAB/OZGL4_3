using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PartyPanelView : MonoBehaviour
{
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text hpText;
    [SerializeField] SkillSlotView[] slotViews;   // 슬롯 4칸

    public void Show(CharacterData data, int currentHp, IReadOnlyList<SkillSlot> slots)
    {
        if (nameText != null) nameText.text = data != null ? data.characterName : "";
        if (hpText != null) hpText.text = data != null ? HpText.Format(currentHp, data.maxHp) : "";


        for (int i = 0; i < slotViews.Length; i++)
        {
            SkillSlot slot = slots != null && i < slots.Count ? slots[i] : null;
            if (slotViews[i] != null) slotViews[i].Bind(slot);
        }
    }
}
