using System;
using System.Collections.Generic;
using UnityEngine;

// 주사위 영역(트레이)에서 DiceView 생성·제거·정리 및 드롭 중계를 담당하는 UI 컴포넌트
public class DiceTrayUI : MonoBehaviour
{
    // 주사위 코어 매니저 참조 (인스펙터에서 연결)
    [SerializeField] private DiceManager _diceManager;

    // 생성할 주사위 UI 프리팹 (인스펙터에서 연결)
    [SerializeField] private DiceView _diceViewPrefab;

    // 주사위들이 정렬되어 들어갈 부모 컨테이너 (HorizontalLayoutGroup 등)
    [SerializeField] private Transform _diceContainer;

    // 드래그 중 최상단 이동에 사용할 루트 캔버스 (비어 있으면 부모에서 자동 탐색)
    [SerializeField] private Canvas _rootCanvas;

    [SerializeField] private BattleController _battleController;


    // 현재 화면에 생성되어 있는 주사위 UI 목록 (key: diceId)
    private Dictionary<int, DiceView> _spawnedViews = new Dictionary<int, DiceView>();

    // 슬롯 드롭 시 호출할 스킬 발동 함수 (BattleController.TryUseSkill 등)
    private Func<int, int, bool> _tryUseSkillHandler;

    private void Awake()
    {
        if (_rootCanvas == null)
        {
            _rootCanvas = GetComponentInParent<Canvas>();
        }

        if (_diceContainer == null)
        {
            _diceContainer = transform;
        }

        if (_diceManager == null)
        {
            _diceManager = FindFirstObjectByType<DiceManager>();
        }

        if (_battleController == null)
        {
            _battleController = FindFirstObjectByType<BattleController>();
        }
    }


    private void Start()
    {
        if(_tryUseSkillHandler == null && _battleController != null)
        {
            SetTryUseSkillHandler(_battleController.TryUseSkill);
        }
    }



    private void OnEnable()
    {
        if (_diceManager == null)
        {
            Debug.LogWarning("DiceTrayUI: 씬에서 DiceManager를 찾지 못했습니다.");
            return;
        }

        _diceManager.OnDiceRolled += HandleDiceRolled;
        _diceManager.OnDiceConsumed += HandleDiceConsumed;
        _diceManager.OnDiceCleared += HandleDiceCleared;
        _diceManager.OnDiceFaceChanged += HandleDiceFaceChanged;
        _diceManager.OnDiceAdded += HandleDiceAdded;
        _diceManager.OnDiceSelectionChanged += HandleDiceSelectionChanged;
    }

    private void OnDisable()
    {
        if (_diceManager == null)
        {
            return;
        }

        _diceManager.OnDiceRolled -= HandleDiceRolled;
        _diceManager.OnDiceConsumed -= HandleDiceConsumed;
        _diceManager.OnDiceCleared -= HandleDiceCleared;
        _diceManager.OnDiceFaceChanged -= HandleDiceFaceChanged;
        _diceManager.OnDiceAdded -= HandleDiceAdded;
        _diceManager.OnDiceSelectionChanged -= HandleDiceSelectionChanged;
    }

    // 외부(BattleController 또는 테스트 스크립트)에서 TryUseSkill 콜백을 연결
    public void SetTryUseSkillHandler(Func<int, int, bool> handler)
    {
        _tryUseSkillHandler = handler;
    }

    // 주사위가 새로 굴려졌을 때 호출되어 DiceView 프리팹 생성
    private void HandleDiceRolled(IReadOnlyList<Dice> rolledDice)
    {
        ClearAllViews();

        if (rolledDice == null || _diceViewPrefab == null || _diceContainer == null)
        {
            return;
        }

        for (int i = 0; i < rolledDice.Count; i++)
        {
            Dice dice = rolledDice[i];
            DiceView view = Instantiate(_diceViewPrefab, _diceContainer);
            view.Initialize(dice, _rootCanvas, HandleDropOnSlot, HandleDiceClicked);
            view.PlayRollAnimation(i * 0.06f);
            _spawnedViews.Add(dice.GetId(), view);
        }
    }

    // 주사위 1개가 소모되었을 때 해당 DiceView만 화면에서 제거
    private void HandleDiceConsumed(int diceId)
    {
        DiceView targetView;
        bool exists = _spawnedViews.TryGetValue(diceId, out targetView);

        if (!exists)
        {
            return;
        }

        _spawnedViews.Remove(diceId);

        if (targetView != null)
        {
            targetView.PlayConsumeAndDestroy();
        }
    }

    // 턴 종료 등으로 전체 주사위가 정리되었을 때 화면의 모든 DiceView를 연출과 함께 제거
    private void HandleDiceCleared()
    {
        foreach (DiceView view in _spawnedViews.Values)
        {
            if (view != null)
            {
                view.PlayClearAndDestroy();
            }
        }

        _spawnedViews.Clear();
    }

    // DiceView가 슬롯에 드롭되었을 때 BattleController.TryUseSkill로 중계
    private bool HandleDropOnSlot(int diceId, int slotId)
    {
        if (_tryUseSkillHandler == null)
        {
            Debug.LogWarning("DiceTrayUI: TryUseSkill 핸들러가 연결되지 않았습니다.");
            return false;
        }

        return _tryUseSkillHandler.Invoke(diceId, slotId);
    }

    // 현재 생성된 모든 DiceView 오브젝트를 파괴하고 딕셔너리 초기화
    private void ClearAllViews()
    {
        foreach (DiceView view in _spawnedViews.Values)
        {
            if (view != null)
            {
                Destroy(view.gameObject);
            }
        }

        _spawnedViews.Clear();
    }


    // 특정 주사위의 눈금이 변경(증감/리롤)되었을 때 해당 DiceView 텍스트만 새로고침
    private void HandleDiceFaceChanged(int diceId, int newFace)
    {
        DiceView targetView;
        bool exists = _spawnedViews.TryGetValue(diceId, out targetView);

        if (!exists)
        {
            return;
        }

        if (targetView != null)
        {
            targetView.PlayFaceChangedAnimation();
        }
    }

    private void HandleDiceAdded(Dice addedDice)
    {
        if (addedDice == null || _diceViewPrefab == null || _diceContainer == null)
        {
            return;
        }

        int diceId = addedDice.GetId();
        if (_spawnedViews.ContainsKey(diceId))
        {
            return;
        }

        DiceView view = Instantiate(_diceViewPrefab, _diceContainer);
        view.Initialize(addedDice, _rootCanvas, HandleDropOnSlot, HandleDiceClicked);
        view.PlayRollAnimation(0f);
        _spawnedViews.Add(diceId, view);
    }

    // DiceView 클릭 시 DiceManager에 선택 토글 요청
    private void HandleDiceClicked(int diceId)
    {
        if (_diceManager == null)
        {
            return;
        }

        _diceManager.SelectDice(diceId);
    }

    // 선택된 주사위가 바뀌었을 때 해당 DiceView만 강조 표시
    private void HandleDiceSelectionChanged(int selectedDiceId)
    {
        foreach (KeyValuePair<int, DiceView> pair in _spawnedViews)
        {
            DiceView view = pair.Value;
            if (view == null)
            {
                continue;
            }

            bool isSelected = pair.Key == selectedDiceId;
            view.SetSelected(isSelected);
        }
    }
}
