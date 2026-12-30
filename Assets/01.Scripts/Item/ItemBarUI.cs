using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 보유 중인 아이템 목록을 화면에 나열하고 클릭 시 ItemManager로 사용 요청을 전달하는 패널 UI
public class ItemBarUI : MonoBehaviour
{
    // 아이템 보유·사용을 담당하는 매니저 (인스펙터에서 연결)
    [SerializeField] private ItemManager _itemManager;

    // 생성할 아이템 버튼 프리팹 (인스펙터에서 연결)
    [SerializeField] private ItemSlotUI _slotPrefab;

    // 아이템 버튼들이 나열될 부모 컨테이너 (HorizontalLayoutGroup 등)
    [SerializeField] private Transform _slotContainer;

    // 현재 화면에 생성되어 있는 아이템 슬롯 목록
    private List<ItemSlotUI> _spawnedSlots = new List<ItemSlotUI>();

    private void Awake()
    {
        if (_itemManager == null)
        {
            _itemManager = FindFirstObjectByType<ItemManager>();
        }

        if (_slotContainer == null)
        {
            _slotContainer = transform;
        }
    }

    private void OnEnable()
    {
        if (_itemManager != null)
        {
            _itemManager.OnInventoryChanged += RefreshUI;
        }
        else
        {
            Debug.LogWarning("ItemBarUI: 씬에서 ItemManager를 찾지 못했습니다.");
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        if (_itemManager != null)
        {
            _itemManager.OnInventoryChanged -= RefreshUI;
        }
    }

    // 테스트 씬 빌더나 코드에서 참조를 주입할 때 사용
    public void SetReferences(ItemManager itemManager, ItemSlotUI slotPrefab, Transform slotContainer)
    {
        if (_itemManager != null && isActiveAndEnabled)
        {
            _itemManager.OnInventoryChanged -= RefreshUI;
        }

        _itemManager = itemManager;
        _slotPrefab = slotPrefab;
        _slotContainer = slotContainer;

        if (_itemManager != null && isActiveAndEnabled)
        {
            _itemManager.OnInventoryChanged += RefreshUI;
            RefreshUI();
        }
    }

    // 현재 보유 중인 아이템 목록에 맞춰 UI 슬롯을 전부 다시 그림
    public void RefreshUI()
    {
        ClearAllSlots();

        if (_itemManager == null || _slotPrefab == null || _slotContainer == null)
        {
            return;
        }

        ItemDatabase database = _itemManager.GetItemDatabase();
        IReadOnlyDictionary<string, int> ownedItems = _itemManager.GetOwnedItems();

        if (database == null || ownedItems == null)
        {
            return;
        }

        foreach (KeyValuePair<string, int> pair in ownedItems)
        {
            string itemId = pair.Key;
            int count = pair.Value;

            if (count <= 0)
            {
                continue;
            }

            ItemData itemData;
            if (!database.TryGetItem(itemId, out itemData))
            {
                continue;
            }

            ItemSlotUI slot = Instantiate(_slotPrefab, _slotContainer);
            slot.Initialize(itemData, count, HandleSlotClicked);
            _spawnedSlots.Add(slot);
        }

        // ScrollRect Content의 ContentSizeFitter가 같은 프레임에 가로 길이를 즉시 갱신하도록 강제 리빌드
        RectTransform containerRect = _slotContainer as RectTransform;
        if (containerRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
        }
    }

    // 슬롯 클릭 시 ItemManager에 사용 요청
    private void HandleSlotClicked(string itemId)
    {
        if (_itemManager == null)
        {
            Debug.LogWarning("ItemBarUI: ItemManager가 연결되지 않았습니다.");
            return;
        }

        _itemManager.TryUseItem(itemId);
    }

    // 현재 생성된 슬롯 오브젝트를 모두 파괴하고 리스트 초기화
    private void ClearAllSlots()
    {
        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
            {
                // Destroy는 프레임 끝에 처리되므로 즉시 비활성화하여 Layout 계산에서 제외
                _spawnedSlots[i].gameObject.SetActive(false);
                Destroy(_spawnedSlots[i].gameObject);
            }
        }

        _spawnedSlots.Clear();
    }
}
