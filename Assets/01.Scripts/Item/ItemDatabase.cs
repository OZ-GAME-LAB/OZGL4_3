using System.Collections.Generic;
using UnityEngine;

// 전체 아이템 목록을 보관
// itemId로 ItemData를 조회
[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Game/ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    // 게임에 존재하는 모든 ItemData 에셋을 인스펙터에서 등록
    [SerializeField] private List<ItemData> _items = new List<ItemData>();

    // ID 조회를 위한 캐시
    private Dictionary<string, ItemData> _lookup;

    private void OnEnable()
    {
        // 에셋이 다시 로드되거나 인스펙터가 갱신될 때 캐시 초기화
        _lookup = null;
    }

    // itemId에 해당하는 ItemData를 찾아 반환 (없으면 false)
    public bool TryGetItem(string itemId, out ItemData itemData)
    {
        itemData = null;

        if (string.IsNullOrWhiteSpace(itemId))
        {
            return false;
        }

        if (_lookup == null)
        {
            BuildLookup();
        }

        return _lookup.TryGetValue(itemId, out itemData);
    }

    // 등록된 전체 아이템 목록 반환
    public IReadOnlyList<ItemData> GetAllItems()
    {
        return _items;
    }

    // 리스트를 딕셔너리로 변환 (중복 ID나 빈 항목 방어)
    private void BuildLookup()
    {
        _lookup = new Dictionary<string, ItemData>();

        if (_items == null)
        {
            return;
        }

        for (int i = 0; i < _items.Count; i++)
        {
            ItemData data = _items[i];
            if (data == null)
            {
                continue;
            }

            string id = data.GetItemId();
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogWarning("ItemDatabase: 비어 있는 _itemId가 있습니다 (" + data.name + ")");
                continue;
            }

            if (_lookup.ContainsKey(id))
            {
                Debug.LogWarning("ItemDatabase: 중복된 _itemId가 발견되었습니다: " + id);
                continue;
            }

            _lookup.Add(id, data);
        }
    }
}