using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 단독 테스트용 스킬 슬롯 조건 종류
public enum DummySlotCondition
{
    Any,
    AtLeastFour,
    OddOnly,
    EvenOnly
}

// 팀원 스킬 슬롯이 준비되기 전 단독 테스트에 사용하는 임시 슬롯
public class DummySkillSlot : MonoBehaviour, IDiceDropTarget
{
    [SerializeField] private int _slotId;
    [SerializeField] private DummySlotCondition _condition = DummySlotCondition.Any;
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private TMP_Text _labelText;

    private bool _isUsedThisTurn;

    // 초기 설정용 (테스트 씬 자동 생성기에서 호출)
    public void Setup(int slotId, DummySlotCondition condition, Image backgroundImage, TMP_Text labelText)
    {
        _slotId = slotId;
        _condition = condition;
        _backgroundImage = backgroundImage;
        _labelText = labelText;
        ResetForTurn();
    }

    // IDiceDropTarget 구현: 이 슬롯의 고유 ID 반환
    public int GetSlotId()
    {
        return _slotId;
    }

    // 이번 턴에 이미 사용했는지 여부 반환
    public bool IsUsedThisTurn()
    {
        return _isUsedThisTurn;
    }

    // 넘겨받은 눈금이 이 슬롯의 발동 조건을 만족하는지 검사
    public bool CanActivate(int face)
    {
        if (_isUsedThisTurn)
        {
            return false;
        }

        if (_condition == DummySlotCondition.Any)
        {
            return true;
        }

        if (_condition == DummySlotCondition.AtLeastFour)
        {
            return face >= 4;
        }

        if (_condition == DummySlotCondition.OddOnly)
        {
            return (face % 2) == 1;
        }

        if (_condition == DummySlotCondition.EvenOnly)
        {
            return (face % 2) == 0;
        }

        return false;
    }

    // 스킬 발동 성공 시 이번 턴 사용 완료로 표시
    public void MarkUsed()
    {
        _isUsedThisTurn = true;
        RefreshVisual();
    }

    // 새 턴 시작 시 다시 사용 가능 상태로 초기화
    public void ResetForTurn()
    {
        _isUsedThisTurn = false;
        RefreshVisual();
    }

    // 슬롯 상태에 따라 배경색과 텍스트 갱신
    private void RefreshVisual()
    {
        if (_backgroundImage != null)
        {
            if (_isUsedThisTurn)
            {
                _backgroundImage.color = new Color(0.35f, 0.35f, 0.35f, 1f);
            }
            else
            {
                _backgroundImage.color = new Color(0.22f, 0.38f, 0.58f, 1f);
            }
        }

        if (_labelText != null)
        {
            string conditionLabel = GetConditionLabel();
            if (_isUsedThisTurn)
            {
                _labelText.text = "Slot " + _slotId + "\n(" + conditionLabel + ")\n[USED]";
            }
            else
            {
                _labelText.text = "Slot " + _slotId + "\n(" + conditionLabel + ")";
            }
        }
    }

    private string GetConditionLabel()
    {
        if (_condition == DummySlotCondition.AtLeastFour)
        {
            return "4+";
        }

        if (_condition == DummySlotCondition.OddOnly)
        {
            return "ODD";
        }

        if (_condition == DummySlotCondition.EvenOnly)
        {
            return "EVEN";
        }

        return "ANY";
    }
}
