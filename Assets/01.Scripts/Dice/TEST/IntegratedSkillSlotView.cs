using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 통합 테스트 씬에서 실제 BattleController와 연동되는 스킬 슬롯 UI (IDiceDropTarget 구현)
public class IntegratedSkillSlotView : MonoBehaviour, IDiceDropTarget
{
    [SerializeField] private int _slotId;
    [SerializeField] private SkillData _skillData;
    [SerializeField] private TMP_Text _labelText;

    // 에디터 씬 생성기에서 초기값 연결
    public void Setup(int slotId, SkillData skillData, TMP_Text labelText)
    {
        _slotId = slotId;
        _skillData = skillData;
        _labelText = labelText;
        RefreshLabel();
    }

    // IDiceDropTarget 구현: BattleController.TryUseSkill에 전달할 슬롯 ID 반환
    public int GetSlotId()
    {
        return _slotId;
    }

    // SkillData 정보를 슬롯 UI 텍스트에 표시
    public void RefreshLabel()
    {
        if (_labelText == null)
        {
            return;
        }

        if (_skillData == null)
        {
            _labelText.text = "슬롯 " + _slotId + "\n(비어 있음)";
            return;
        }

        string faceCondition;
        if (_skillData.requiredFace == 0)
        {
            faceCondition = "아무 눈금";
        }
        else
        {
            faceCondition = "눈금 " + _skillData.requiredFace;
        }

        string effectText;
        if (_skillData.effect != null)
        {
            if (_skillData.effect.type == SkillEffectType.Attack)
            {
                effectText = "공격 " + _skillData.effect.value;
            }
            else
            {
                effectText = "방어 " + _skillData.effect.value;
            }
        }
        else
        {
            effectText = "효과 없음";
        }

        _labelText.text = _skillData.skillName + "\n[" + faceCondition + "]\n" + effectText;
    }
}
