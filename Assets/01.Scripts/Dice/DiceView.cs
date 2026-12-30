using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;


// 주사위 1개의 눈금 표시와 드래그 앤 드롭을 담당하는 UI 컴포넌트
[RequireComponent(typeof(CanvasGroup))]
public class DiceView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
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

    // 주사위 클릭 시 diceId를 전달할 콜백 (선택 토글용)
    private Action<int> _onClickDice;

    // 선택 상태 강조용 외곽선 및 상태 플래그
    private Outline _selectionOutline;
    private bool _isSelected;


    // 드래그 실패 또는 빈 공간 드롭 시 돌아갈 원래 위치 정보
    private Transform _originParent;
    private int _originSiblingIndex;
    private Vector2 _originAnchoredPosition;
    private bool _isDragging;

    
    // 굴림 연출 상태 및 비동기 취소 토큰
    private bool _isRolling;
   
    private bool _isClosing;


    private CancellationTokenSource _animCts;
    private const float RollDuration = 0.32f;
    private const float ShuffleInterval = 0.05f;
    



    private const float DragScale = 1.12f;
    private const float SelectedScale = 1.08f;
    private const float SelectScaleDuration = 0.12f;

    private void OnDestroy()
    {
        CancelAndKillAnimations();
    }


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

        // 선택 강조용 Outline 컴포넌트 준비 (프리팹 수정 없이 자동 동작)
        _selectionOutline = GetComponent<Outline>();
        if (_selectionOutline == null)
        {
            _selectionOutline = gameObject.AddComponent<Outline>();
        }
        _selectionOutline.effectColor = new Color(1f, 0.84f, 0.18f, 1f);
        _selectionOutline.effectDistance = new Vector2(5f, -5f);
        _selectionOutline.enabled = false;
    }

    // 트레이 UI가 프리팹 생성 직후 주사위 데이터와 콜백을 주입
    public void Initialize(Dice dice, Canvas rootCanvas, Func<int, int, bool> onDropOnSlot, Action<int> onClickDice = null)
    {
        _dice = dice;
        _rootCanvas = rootCanvas;
        _onDropOnSlot = onDropOnSlot;
        _onClickDice = onClickDice;
        _isSelected = false;

        if (_selectionOutline != null)
        {
            _selectionOutline.enabled = false;
        }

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

    // 주사위 좌클릭 시 선택 토글 콜백 전달 (드래그·굴림·종료 중에는 무시)
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (eventData.dragging || _isDragging || _isRolling || _isClosing)
        {
            return;
        }

        if (_dice == null || _dice.IsConsumed() || _onClickDice == null)
        {
            return;
        }

        _onClickDice.Invoke(_dice.GetId());
    }

    // 선택 상태에 따라 금색 외곽선과 DOTween 크기 강조 적용
    public void SetSelected(bool isSelected)
    {
        if (_isClosing)
        {
            return;
        }

        _isSelected = isSelected;

        if (_selectionOutline != null)
        {
            _selectionOutline.enabled = _isSelected;
        }

        if (!_isDragging && !_isRolling && _rectTransform != null)
        {
            _rectTransform.DOKill();
            _rectTransform.DOScale(GetIdleScale(), SelectScaleDuration).SetEase(Ease.OutQuad);
        }
    }

    private Vector3 GetIdleScale()
    {
        if (_isSelected)
        {
            return Vector3.one * SelectedScale;
        }

        return Vector3.one;
    }



    // 드래그 시작 시 원래 위치 기억 및 최상단 레이어 이동
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_dice == null || _dice.IsConsumed() || _isRolling || _isClosing)
        {
            return;
        }

        if (_rootCanvas == null)
        {
            _rootCanvas = GetComponentInParent<Canvas>();
        }

        _isDragging = true;

        _rectTransform.DOKill();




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

        // 탁자에서 집어 드는 느낌으로 살짝 확대 후 커서 위치로 이동
        _rectTransform.DOScale(DragScale, 0.1f).SetEase(Ease.OutQuad);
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

            PlayRejectAndReturnAsync().Forget();
            return;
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
        if (_isClosing) 
        {
            return;
        }
        _rectTransform.DOKill();
        _rectTransform.localScale = GetIdleScale();
        _rectTransform.localRotation = Quaternion.identity;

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

    // 굴림 연출 시작
    public void PlayRollAnimation(float delaySeconds)
    {
        PlayRollAnimationAsync(delaySeconds).Forget();
    }

    private async UniTaskVoid PlayRollAnimationAsync(float delaySeconds)
    {
        if (_animCts != null)
        {
            _animCts.Cancel();
            _animCts.Dispose();
        }

        _animCts = new CancellationTokenSource();
        CancellationToken token = _animCts.Token;

        _isRolling = true;

        // 시작 상태 세팅 : 작고 투명하며 기울어진 상태
        _rectTransform.DOKill();
        _rectTransform.localScale = Vector3.one * 0.25f;
        _rectTransform.localRotation = Quaternion.Euler(0f, 0f, -180f);
        _canvasGroup.alpha = 0f;


        // 주사위 순서별 시차 대기 (0초 / 0.06초 / 0.12초)
        if (delaySeconds > 0f)
        {
            bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken: token).SuppressCancellationThrow();

            if (canceled)
            {
                return;
            }
        }

        // 등장 페이드 + 탄성 확대 + 360도 회전 (DOTween)
        _canvasGroup.DOFade(1f, 0.12f);
        _rectTransform.DOScale(Vector3.one, RollDuration).SetEase(Ease.OutBack);
        _rectTransform.DORotate(new Vector3(0f, 0f, -360f), RollDuration, RotateMode.FastBeyond360).SetEase(Ease.OutCubic);

        // 굴러가는 동안 0.05초마다 눈금 셔플 (UniTask)
        IReadOnlyList<int> faces = null;
        if (_dice != null)
        {
            faces = _dice.GetFaces();
        }

        float elapsed = 0f;
        while (elapsed < RollDuration)
        {
            if (_faceText != null && faces != null && faces.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, faces.Count);
                _faceText.text = faces[randomIndex].ToString();
            }

            bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(ShuffleInterval), cancellationToken: token).SuppressCancellationThrow();
            if (canceled)
            {
                return;
            }

            elapsed += ShuffleInterval;
        }

        // 착지 완료: 실제 눈금으로 고정 + 톡 튀는 펀치
        _rectTransform.localRotation = Quaternion.identity;
        _rectTransform.localScale = Vector3.one;
        RefreshUI();
        _rectTransform.DOPunchScale(new Vector3(0.16f, 0.16f, 0f), 0.16f, 5, 0.7f);

        _isRolling = false;

    }


    private async UniTaskVoid PlayRejectAndReturnAsync()
    {
        if (_animCts != null)
        {
            _animCts.Cancel();
            _animCts.Dispose();
        }
        _animCts = new CancellationTokenSource();
        CancellationToken token = _animCts.Token;

        // 떨리는 0.18초 동안 다시 집지 못하게 잠시 막기
        _canvasGroup.blocksRaycasts = false;

        _rectTransform.DOKill();
        _rectTransform.DOScale(Vector3.one, 0.1f);
        // 0.18초 동안 가로(X)로만 18픽셀 강도, 진동수 20으로 좌우 흔들림
        _rectTransform.DOShakeAnchorPos(0.18f, new Vector2(18f, 0f), 20, 0f, false, true);

        bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(0.18f), cancellationToken: token).SuppressCancellationThrow();
        if (canceled)
        {
            return;
        }

        _canvasGroup.blocksRaycasts = true;
        ReturnToOrigin();
    }

    // 눈금 증감 또는 리롤 시 숫자를 갱신하고 톡 튀어오르는 강조 연출
    public void PlayFaceChangedAnimation()
    {
        if (_isClosing || _rectTransform == null)
        {
            return;
        }

        RefreshUI();
        _rectTransform.DOKill();
        _rectTransform.localScale = GetIdleScale();
        _rectTransform.DOPunchScale(new Vector3(0.22f, 0.22f, 0f), 0.2f, 6, 0.8f);
    }

    // 스킬 발동 성공으로 소모될 때 축소·페이드아웃 후 파괴
    public void PlayConsumeAndDestroy()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        _isDragging = false;
        _isSelected = false;
        if (_selectionOutline != null)
        {
            _selectionOutline.enabled = false;
        }
        _canvasGroup.blocksRaycasts = false;
        CancelAndKillAnimations();

        PlayConsumeAndDestroyAsync().Forget();
    }

    private async UniTaskVoid PlayConsumeAndDestroyAsync()
    {
        _animCts = new CancellationTokenSource();
        CancellationToken token = _animCts.Token;

        _rectTransform.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InBack);
        _canvasGroup.DOFade(0f, 0.15f);

        bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(0.16f), cancellationToken: token).SuppressCancellationThrow();
        if (canceled)
        {
            return;
        }

        Destroy(gameObject);
    }

    // 턴 종료로 남은 주사위가 정리될 때 아래로 내려가며 페이드아웃 후 파괴
    public void PlayClearAndDestroy()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        _isDragging = false;
        _isSelected = false;
        if (_selectionOutline != null)
        {
            _selectionOutline.enabled = false;
        }
        _canvasGroup.blocksRaycasts = false;
        CancelAndKillAnimations();

        // 다음 턴 주사위와 HorizontalLayoutGroup에서 겹치지 않게 캔버스 최상단으로 분리
        if (_rootCanvas != null && transform.parent != _rootCanvas.transform)
        {
            transform.SetParent(_rootCanvas.transform, true);
        }

        PlayClearAndDestroyAsync().Forget();
    }

    private async UniTaskVoid PlayClearAndDestroyAsync()
    {
        _animCts = new CancellationTokenSource();
        CancellationToken token = _animCts.Token;

        Vector2 targetPos = _rectTransform.anchoredPosition + new Vector2(0f, -40f);
        _rectTransform.DOAnchorPos(targetPos, 0.15f).SetEase(Ease.InQuad);
        _rectTransform.DOScale(Vector3.one * 0.85f, 0.15f);
        _canvasGroup.DOFade(0f, 0.15f);

        bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(0.16f), cancellationToken: token).SuppressCancellationThrow();
        if (canceled)
        {
            return;
        }

        Destroy(gameObject);
    }

    private void CancelAndKillAnimations()
    {
        if (_animCts != null)
        {
            _animCts.Cancel();
            _animCts.Dispose();
            _animCts = null;
        }

        if (_rectTransform != null)
        {
            _rectTransform.DOKill();
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.DOKill();
        }
    }
}
