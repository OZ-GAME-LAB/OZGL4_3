using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 팀원 BattleController 없이 주사위 MVP 흐름을 단독 테스트하는 컨트롤러
public class DiceMvpTestController : MonoBehaviour
{
    [SerializeField] private DiceManager _diceManager;
    [SerializeField] private DiceTrayUI _diceTrayUI;
    [SerializeField] private List<DummySkillSlot> _dummySlots = new List<DummySkillSlot>();
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private int _rollCount = 3;

    // 테스트 씬 자동 생성기에서 참조 연결용으로 호출
    public void Setup(DiceManager diceManager, DiceTrayUI diceTrayUI, List<DummySkillSlot> dummySlots, TMP_Text statusText)
    {
        _diceManager = diceManager;
        _diceTrayUI = diceTrayUI;
        _dummySlots = dummySlots;
        _statusText = statusText;
    }

    private void Start()
    {
        if (_diceTrayUI != null)
        {
            _diceTrayUI.SetTryUseSkillHandler(TryUseSkill);
        }

        StartNewTurn();
    }

    // 버튼 연결용: 새 턴 시작 (슬롯 초기화 + 주사위 3개 굴리기)
    public void StartNewTurn()
    {
        for (int i = 0; i < _dummySlots.Count; i++)
        {
            if (_dummySlots[i] != null)
            {
                _dummySlots[i].ResetForTurn();
            }
        }

        if (_diceManager != null)
        {
            _diceManager.RollDice(_rollCount);
        }

        UpdateStatus("Turn Start: Rolled " + _rollCount + " dice.", "새 턴 시작: 주사위 " + _rollCount + "개를 굴렸습니다.");
    }

    // 버튼 연결용: 플레이어 턴 종료 (남은 주사위 전부 정리)
    public void EndPlayerTurn()
    {
        if (_diceManager != null)
        {
            _diceManager.ClearDice();
        }

        UpdateStatus("Turn End: Cleared remaining dice.", "턴 종료: 남은 주사위를 모두 정리했습니다.");
    }

    // BattleController.TryUseSkill(int dieId, int slotId) 역할을 대신하는 테스트 메서드
    public bool TryUseSkill(int diceId, int slotId)
    {
        if (_diceManager == null)
        {
            return false;
        }

        Dice dice;
        bool hasDice = _diceManager.TryGetDice(diceId, out dice);
        if (!hasDice)
        {
            UpdateStatus("Fail: Invalid dice (" + diceId + ")", "실패: 사용할 수 없는 주사위입니다. (ID: " + diceId + ")");
            return false;
        }

        DummySkillSlot targetSlot = FindSlot(slotId);
        if (targetSlot == null)
        {
            UpdateStatus("Fail: Slot not found (" + slotId + ")", "실패: 존재하지 않는 슬롯입니다. (Slot: " + slotId + ")");
            return false;
        }

        if (targetSlot.IsUsedThisTurn())
        {
            UpdateStatus("Fail: Slot " + slotId + " already used.", "실패: 슬롯 " + slotId + "은 이번 턴에 이미 사용했습니다.");
            return false;
        }

        if (!targetSlot.CanActivate(dice.GetFace()))
        {
            UpdateStatus("Fail: Face " + dice.GetFace() + " does not match Slot " + slotId, "실패: 눈금 " + dice.GetFace() + "은 슬롯 " + slotId + " 조건에 맞지 않습니다.");
            return false;
        }

        // 조건 통과: 슬롯 사용 처리 + 주사위 소모
        targetSlot.MarkUsed();
        _diceManager.ConsumeDice(diceId);

        UpdateStatus("Success! Face " + dice.GetFace() + " -> Slot " + slotId, "성공! 주사위(눈금 " + dice.GetFace() + ")로 슬롯 " + slotId + " 스킬 발동!");
        return true;
    }

    private DummySkillSlot FindSlot(int slotId)
    {
        for (int i = 0; i < _dummySlots.Count; i++)
        {
            DummySkillSlot slot = _dummySlots[i];
            if (slot != null && slot.GetSlotId() == slotId)
            {
                return slot;
            }
        }

        return null;
    }

    private void UpdateStatus(string uiMessage, string logMessage)
    {
        Debug.Log("[DiceMvpTest] " + logMessage);

        if (_statusText != null)
        {
            _statusText.text = uiMessage;
        }
    }
}
