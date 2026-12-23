using UnityEngine;



[CreateAssetMenu(fileName = "NewItemData", menuName = "Game/Item")]
public class ItemData : ScriptableObject
{
    // RunData.Items의 키와 일치해야함
    // 고유 ID
    [SerializeField] private string _itemId = "item_id";

    // UI에 표시할 아이템 이름
    [SerializeField] private string _itemName = "새 아이템";

    // UI 및 툴팁에 표시할 아이템 설명
    [TextArea]
    [SerializeField] private string _description = "아이템 설명";


    // UI 아이콘 이미지
    [SerializeField] private Sprite _icon;

    // 상점 구매 기준 가격(상점 연동용)
    [SerializeField] private int _price;

    // 아이템 사용 시 실행 될 효과 종류
    [SerializeField] private ItemEffectType _effectType = ItemEffectType.ModifyAllFaces;


    // 효과 수치 (예: ModifyAllFaces일 때 +1 또는 -1)
    [SerializeField] private int _effectValue = 1;

    // AddDice 효과일 때 추가할 특수 주사위 데이터( Empty 시 기본 1-6 주사위 추가 )
    [SerializeField] private DiceData _bonusDiceData;

    public string GetItemId()
    {
        return _itemId;
    }

    public string GetItemName()
    {
        return _itemName;
    }

    public string GetDescription()
    {
        return _description;
    }

    public Sprite GetIcon()
    {
        return _icon;
    }

    public int GetPrice()
    {
        return _price;
    }

    public ItemEffectType GetEffectType()
    {
        return _effectType;
    }

    public int GetEffectValue()
    {
        return _effectValue;
    }

    public DiceData GetBonusDiceData()
    {
        return _bonusDiceData;
    }

}
