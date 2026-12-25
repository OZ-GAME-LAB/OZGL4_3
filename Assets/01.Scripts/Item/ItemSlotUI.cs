using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;


[RequireComponent(typeof(Button))]
public class ItemSlotUI : MonoBehaviour
{ 
    
    // 클릭 이벤트를 받을 버튼 컴포넌트
    [SerializeField] private Button _button;


    // 아이템 아이콘 이미지 (아이콘 스프라이트가 없으면 자동으로 숨김)
    [SerializeField] private Image _iconImage;


    [SerializeField] private TMP_Text _nameText;



    [SerializeField] private TMP_Text _countText;




    private string _itemId;
    private Action<string> _onClickCallback;

    private void Awake()
    {
        if(_button == null)
        {
            _button = GetComponent<Button>();
        }

        if(_button != null)
        {
            _button.onClick.AddListener(HandleClick);
        }
    }

    private void OnDestroy()
    {
        if(_button != null)
        {
            _button.onClick.RemoveListener(HandleClick);
        }
    }



    // ItemBarUI가 프리팹 생성 직후 아이템 정보와 클릭 콜백을 주입
    public void Initialize(ItemData itemData, int count, Action<string> onClickCallback)
    {
        if(itemData == null)
        {
            return;
        }

        _itemId = itemData.GetItemId();
        _onClickCallback = onClickCallback;

        if (_nameText != null)
        {
            _nameText.text = itemData.GetItemName();
        }

        if (_countText != null)
        {
            _countText.text = "x" + count.ToString();
        }

        if (_iconImage != null)
        {
            Sprite icon = itemData.GetIcon();
            if (icon != null)
            {
                _iconImage.sprite = icon;
                _iconImage.gameObject.SetActive(true);
            }
            else
            {
                _iconImage.gameObject.SetActive(false);
            }
        }
    }


    // 이 슬롯이 표현 중인 아이템 ID 반환
    public string GetItemId()
    {
        return _itemId;
    }

    // 버튼 클릭 시 ItemBarUI로 itemId 전달
    private void HandleClick()
    {
        if (string.IsNullOrWhiteSpace(_itemId) || _onClickCallback == null)
        {
            return;
        }

        _onClickCallback.Invoke(_itemId);
    }

}
