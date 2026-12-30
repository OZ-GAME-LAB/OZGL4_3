using System;
using System.Collections.Generic;
using OZGL.Progression;
using UnityEngine;

// 아이템 보유·획득·사용을 관리하고 RunData 및 DiceManager와 연결하는 매니저
public class ItemManager : MonoBehaviour
{
    // itemId로 ItemData를 조회할 데이터베이스 에셋 (인스펙터에서 연결)
    [SerializeField] private ItemDatabase _itemDatabase;

    // 아이템 효과를 적용할 주사위 매니저 (인스펙터에서 연결)
    [SerializeField] private DiceManager _diceManager;

    [SerializeField] private BattleController _battleController;



    // RunManager.Current가 없는 단독 테스트 씬에서 사용할 임시 인벤토리
    private Dictionary<string, int> _localItems = new Dictionary<string, int>();

    // 인벤토리 보유 목록이나 개수가 변했을 때 UI 갱신용 이벤트
    public event Action OnInventoryChanged;

    // 아이템 1회 사용이 성공했을 때 알림 이벤트
    public event Action<ItemData> OnItemUsed;



    private void Awake()
    {
        if (_diceManager == null)
        {
            _diceManager = FindFirstObjectByType<DiceManager>();
        }

        if (_battleController == null)
        {
            _battleController = FindFirstObjectByType<BattleController>();
        }
    }


    // 기존 2인자 호출 호환을 위해 battleController는 기본값 null
    public void SetReferences(ItemDatabase itemDatabase, DiceManager diceManager, BattleController battleController = null)
    {
        _itemDatabase = itemDatabase;
        _diceManager = diceManager;

        if (battleController != null)
        {
            _battleController = battleController;
        }
    }

    public ItemDatabase GetItemDatabase()
    {
        return _itemDatabase;
    }

    // 아이템 획득 (실제 런 중이면 RunData에, 아니면 로컬 인벤토리에 추가)
    public bool AddItem(string itemId, int count = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId) || count <= 0)
        {
            return false;
        }

        RunData currentRun = RunManager.Current;
        if (currentRun != null)
        {
            currentRun.AddItem(itemId, count);
        }
        else
        {
            int owned = 0;
            _localItems.TryGetValue(itemId, out owned);
            _localItems[itemId] = owned + count;
        }

        NotifyInventoryChanged();
        return true;
    }

    // 특정 itemId의 현재 보유 개수 반환
    public int GetItemCount(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return 0;
        }

        IReadOnlyDictionary<string, int> items = GetOwnedItems();
        int count = 0;
        if (items.TryGetValue(itemId, out count))
        {
            return count;
        }

        return 0;
    }

    // 현재 보유 중인 모든 아이템 (itemId -> 개수) 조회
    public IReadOnlyDictionary<string, int> GetOwnedItems()
    {
        RunData currentRun = RunManager.Current;
        if (currentRun != null)
        {
            return currentRun.Items;
        }

        return _localItems;
    }

    // 아이템 1개 사용 시도 (효과가 실제로 적용되었을 때만 개수 1 차감)
    public bool TryUseItem(string itemId)
    {
        if (!CanUseItemNow())
        {
            return false;
        }

        if (_itemDatabase == null)
        {
            Debug.LogWarning("ItemManager: ItemDatabase가 연결되지 않았습니다.");
            return false;
        }

        ItemData itemData;


        if (!_itemDatabase.TryGetItem(itemId, out itemData))
        {
            Debug.LogWarning("ItemManager: 등록되지 않은 itemId입니다: " + itemId);
            return false;
        }

        if (GetItemCount(itemId) <= 0)
        {
            return false;
        }

        if (!ApplyItemEffect(itemData))
        {
            return false;
        }

        if (!RemoveItemInternal(itemId, 1))
        {
            return false;
        }

        if (OnItemUsed != null)
        {
            OnItemUsed.Invoke(itemData);
        }

        NotifyInventoryChanged();
        return true;
    }

    // 아이템 효과 종류에 따라 DiceManager 메서드 실행
    private bool ApplyItemEffect(ItemData itemData)
    {
        if (itemData == null)
        {
            return false;
        }

        if (_diceManager == null)
        {
            Debug.LogWarning("ItemManager: DiceManager가 연결되지 않았습니다.");
            return false;
        }

        ItemEffectType effectType = itemData.GetEffectType();

        switch (effectType)
        {
            case ItemEffectType.ModifyAllFaces:
                return ApplyModifyAllFaces(itemData.GetEffectValue());

            case ItemEffectType.RerollAll:
                return ApplyRerollAll();

            case ItemEffectType.AddDice:
                return ApplyAddDice(itemData.GetBonusDiceData());

            case ItemEffectType.ModifySelectedFace:
                return ApplyModifySelectedFace(itemData.GetEffectValue());

            case ItemEffectType.RerollSelected:
                return ApplyRerollSelected();

            case ItemEffectType.SetSelectedFace:
                return ApplySetSelectedFace(itemData.GetEffectValue());

            case ItemEffectType.FlipSelectedFace:
                return ApplyFlipSelectedFace();

            default:
                return false;
        }
    }

    // 현재 남아 있는 모든 주사위의 눈금을 delta만큼 증감
    private bool ApplyModifyAllFaces(int delta)
    {
        IReadOnlyList<Dice> activeDice = _diceManager.GetActiveDice();
        if (activeDice == null || activeDice.Count == 0)
        {
            return false;
        }

        bool appliedAny = false;
        for (int i = 0; i < activeDice.Count; i++)
        {
            int diceId = activeDice[i].GetId();
            if (_diceManager.ModifyDiceFace(diceId, delta))
            {
                appliedAny = true;
            }
        }

        return appliedAny;
    }

    // 현재 남아 있는 모든 주사위를 다시 굴림
    private bool ApplyRerollAll()
    {
        IReadOnlyList<Dice> activeDice = _diceManager.GetActiveDice();
        if (activeDice == null || activeDice.Count == 0)
        {
            return false;
        }

        bool appliedAny = false;
        for (int i = 0; i < activeDice.Count; i++)
        {
            int diceId = activeDice[i].GetId();
            if (_diceManager.RerollDice(diceId))
            {
                appliedAny = true;
            }
        }

        return appliedAny;
    }

    // 턴 도중 주사위 1개 추가 (bonusDiceData가 null이면 기본 1~6 주사위)
    private bool ApplyAddDice(DiceData bonusDiceData)
    {
        Dice added = _diceManager.AddDice(bonusDiceData);
        return added != null;
    }

    // 단일 대상 아이템 사용 전 선택된 주사위가 있는지 공통 검사
    private bool TryGetSelectedDiceId(out int selectedDiceId)
    {
        selectedDiceId = _diceManager.GetSelectedDiceId();
        if (selectedDiceId == -1)
        {
            Debug.Log("ItemManager: 먼저 주사위를 1개 선택해야 사용할 수 있는 아이템입니다.");
            return false;
        }

        return true;
    }

    // 선택한 주사위 1개의 눈금을 delta만큼 증감
    private bool ApplyModifySelectedFace(int delta)
    {
        int selectedDiceId;
        if (!TryGetSelectedDiceId(out selectedDiceId))
        {
            return false;
        }

        return _diceManager.ModifyDiceFace(selectedDiceId, delta);
    }

    // 선택한 주사위 1개만 다시 굴림
    private bool ApplyRerollSelected()
    {
        int selectedDiceId;
        if (!TryGetSelectedDiceId(out selectedDiceId))
        {
            return false;
        }

        return _diceManager.RerollDice(selectedDiceId);
    }

    // 선택한 주사위 1개의 눈금을 targetFace로 고정
    private bool ApplySetSelectedFace(int targetFace)
    {
        int selectedDiceId;
        if (!TryGetSelectedDiceId(out selectedDiceId))
        {
            return false;
        }

        return _diceManager.SetDiceFace(selectedDiceId, targetFace);
    }

    // 선택한 주사위 1개의 눈금을 반대면(7 - 현재 눈금)으로 뒤집음 (1↔6, 2↔5, 3↔4)
    private bool ApplyFlipSelectedFace()
    {
        int selectedDiceId;
        if (!TryGetSelectedDiceId(out selectedDiceId))
        {
            return false;
        }

        Dice targetDice;
        if (!_diceManager.TryGetDice(selectedDiceId, out targetDice))
        {
            return false;
        }

        int flippedFace = 7 - targetDice.GetFace();
        return _diceManager.SetDiceFace(selectedDiceId, flippedFace);
    }

    // 실제 런 중이면 RunData에서, 아니면 로컬 딕셔너리에서 개수 차감
    private bool RemoveItemInternal(string itemId, int count)
    {
        RunData currentRun = RunManager.Current;
        if (currentRun != null)
        {
            return currentRun.TryRemoveItem(itemId, count);
        }

        int owned = 0;
        if (!_localItems.TryGetValue(itemId, out owned) || count <= 0 || count > owned)
        {
            return false;
        }

        if (owned == count)
        {
            _localItems.Remove(itemId);
        }
        else
        {
            _localItems[itemId] = owned - count;
        }

        return true;
    }

    private void NotifyInventoryChanged()
    {
        if (OnInventoryChanged != null)
        {
            OnInventoryChanged.Invoke();
        }
    }

    // 전투 컨트롤러가 존재하면 플레이어 턴일 때만 아이템 사용 허용
    private bool CanUseItemNow()
    {
        if (_battleController == null)
        {
            return true;
        }
        if (_battleController.State != BattleState.PlayerTurn)
        {
            return false;
        }
        return true;
    }
}