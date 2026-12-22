using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 주사위 1개의 눈금 표시와 드래그 앤 드롭을 담당하는 UI 컴포넌트
[RequireComponent(typeof(CanvasGroup))]
public class DiceView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    // 주사위 눈금 숫자를 표시할 텍스트 (인스펙터에서 연결)
    [SerializeField] private TMP_Text _faceText;

    // 특수 주사위 색상을 적용할 배경 이미지 (비어 있으면 Awake에서 자동 탐색)
    [SerializeField] private Image _backgroundImage;

    private Color _defaultBackgroundColor = new Color(0.95f, 0.92f, 0.84f, 1f);

    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Canvas _rootCanvas;

    private Dice _dice;


    // 슬롯에 드롭됐을 때 (diceId, slotId) -> 스킬 발동 성공 여부(bool)를 호출할 콜백
    private Func<int, int, bool> _onDropOnSlot;


    // 드래그 실패 또는 빈 공간 드롭 시 돌아갈 원래 위치 정보
    private Transform _originParent;
    private int _originSiblingIndex;
    private Vector2 _originAnchoredPosition;
    private bool _isDragging;



    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();

        if (_backgroundImage == null)
        {
            _backgroundImage = GetComponent<Image>();
        }

        if (_backgroundImage != null)
        {
            _defaultBackgroundColor = _backgroundImage.color;
        }
    }




    // 트레이 UI가 프리팹 생성 직후 주사위 데이터와 콜백을 주입
    public void Initialize(Dice dice, Canvas rootCanvas, Func<int, int, bool> onDropOnSlot)
    {
        _dice = dice;
        _rootCanvas = rootCanvas;
        _onDropOnSlot = onDropOnSlot;

        RefreshUI();
    }



    // 현재 주사위 눈금과 특수 주사위 배경 색상을 UI에 반영
    public void RefreshUI()
    {
        if (_dice == null)
        {
            return;
        }

        if (_faceText != null)
        {
            _faceText.text = _dice.GetFace().ToString();
        }

        if (_backgroundImage != null)
        {
            DiceData data = _dice.GetData();
            if (data != null)
            {
                _backgroundImage.color = data.GetDiceColor();
            }
            else
            {
                _backgroundImage.color = _defaultBackgroundColor;
            }
        }
    }



    // 이 UI가 표현 중인 주사위의 ID 반환
    public int GetDiceId()
    {
        if (_dice == null)
        {
            return -1;
        }

        return _dice.GetId();
    }




    // 이 UI가 표현 중인 주사위 데이터 반환
    public Dice GetDice()
    {
        return _dice;
    }



    // 드래그 시작 시 원래 위치 기억 및 최상단 레이어 이동
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_dice == null || _dice.IsConsumed())
        {
            return;
        }

        if (_rootCanvas == null)
        {
            _rootCanvas = GetComponentInParent<Canvas>();
        }

        _isDragging = true;

        // 복귀할 원래 부모, 순서, 좌표 저장
        _originParent = transform.parent;
        _originSiblingIndex = transform.GetSiblingIndex();
        _originAnchoredPosition = _rectTransform.anchoredPosition;

        // 드래그 중 다른 UI 위로 보이게 캔버스 최상단으로 임시 이동
        if (_rootCanvas != null)
        {
            transform.SetParent(_rootCanvas.transform, true);
            transform.SetAsLastSibling();
        }

        // 주사위 자신이 마우스 레이캐스트를 막지 않도록 꺼둠 (밑의 슬롯 감지를 위해 필수)
        _canvasGroup.blocksRaycasts = false;

        // 잡는 즉시 커서 위치로 자연스럽게 이동
        MoveToPointer(eventData);
    }

    // 드래그 중 마우스 위치를 따라 이동
    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging || _rootCanvas == null)
        {
            return;
        }

        MoveToPointer(eventData);
    }

    // 앵커 설정(LayoutGroup 등)과 무관하게 마우스 월드 좌표로 이동
    private void MoveToPointer(PointerEventData eventData)
    {
        if (_rootCanvas == null)
        {
            return;
        }

        RectTransform canvasRect = _rootCanvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        Vector3 worldPoint;
        bool converted = RectTransformUtility.ScreenPointToWorldPointInRectangle(
            canvasRect,
            eventData.position,
            eventData.pressEventCamera,
            out worldPoint
        );

        if (converted)
        {
            _rectTransform.position = worldPoint;
        }
    }



    // 드롭 시 밑에 스킬 슬롯이 있는지 확인하고, 실패하면 원래 자리로 복귀
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        _canvasGroup.blocksRaycasts = true;

        int slotId;
        bool hasTarget = TryFindDropSlotId(eventData, out slotId);

        if (hasTarget && _onDropOnSlot != null && _dice != null)
        {
            bool succeeded = _onDropOnSlot.Invoke(_dice.GetId(), slotId);
            if (succeeded)
            {
                // 스킬 발동 성공: DiceManager.ConsumeDice -> OnDiceConsumed로 UI가 제거됨
                return;
            }
        }

        // 빈 공간 드롭 또는 스킬 발동 실패 시 원래 자리로 반환
        ReturnToOrigin();
    }




    // 마우스 포인터 아래의 UI 오브젝트에서 IDiceDropTarget 또는 SkillSlotView 탐색
    private bool TryFindDropSlotId(PointerEventData eventData, out int slotId)
    {
        slotId = -1;
        GameObject hoveredObject = eventData.pointerCurrentRaycast.gameObject;
        if (hoveredObject == null)
        {
            return false;
        }

        // 1. IDiceDropTarget 인터페이스를 구현한 슬롯 우선 탐색
        IDiceDropTarget dropTarget = hoveredObject.GetComponentInParent<IDiceDropTarget>();
        if (dropTarget != null)
        {
            slotId = dropTarget.GetSlotId();
            return true;
        }

        // 2. 캐릭터·스킬 파트의 SkillSlotView 직접 탐색
        SkillSlotView skillSlotView = hoveredObject.GetComponentInParent<SkillSlotView>();
        if (skillSlotView != null && skillSlotView.SlotId >= 0)
        {
            slotId = skillSlotView.SlotId;
            return true;
        }

        return false;
    }






    // 드래그 시작 전의 원래 부모와 위치로 되돌림
    public void ReturnToOrigin()
    {
        if (_originParent != null)
        {
            transform.SetParent(_originParent, false);
            transform.SetSiblingIndex(_originSiblingIndex);

            RectTransform originRect = _originParent as RectTransform;
            if (originRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(originRect);
            }
        }
        else
        {
            _rectTransform.anchoredPosition = _originAnchoredPosition;
        }
    }
}
