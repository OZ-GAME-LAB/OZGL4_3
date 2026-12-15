using TMPro;
using UnityEngine;

public class SkillSlotView : MonoBehaviour
{
    [SerializeField] TMP_Text skillNameText;
    [SerializeField] TMP_Text conditionText;
    [SerializeField] GameObject usedMark;   // 이번 턴 사용 완료 표시 (선택)

    // 주사위 드롭을 받을 때 TryUseSkill(dieId, SlotId)에 넘길 값
    public int SlotId { get; private set; } = -1;

    public void Bind(SkillSlot slot)
    {
        if (slot == null)
        {
            SlotId = -1;
            SetText(skillNameText, SkillText.Empty);
            SetText(conditionText, "");
            SetActive(usedMark, false);
            return;
        }

        SlotId = slot.SlotId;

        if (slot.IsEmpty)
        {
            SetText(skillNameText, SkillText.Empty);
            SetText(conditionText, "");
            SetActive(usedMark, false);
            return;
        }

        SetText(skillNameText, slot.Skill.skillName);
        SetText(conditionText, SkillText.Condition(slot.Skill.requiredFace));
        SetActive(usedMark, slot.IsUsedThisTurn);
    }

    static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }

    static void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}
