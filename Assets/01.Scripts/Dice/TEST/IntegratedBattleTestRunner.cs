using System.Collections.Generic;
using System.Reflection;
using OZGL.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// 5개 파트(전투·캐릭터/스킬·주사위·몬스터·진행)를 한 번에 구동하는 통합 테스트 러너
public class IntegratedBattleTestRunner : MonoBehaviour
{
    [SerializeField] private BattleController _battleController;
    [SerializeField] private DiceManager _diceManager;
    [SerializeField] private ItemManager _itemManager;
    [SerializeField] private EnemyController _enemyController;
    [SerializeField] private BattleSetup _battleSetup;
    [SerializeField] private List<SkillSlotView> _skillSlotViews = new List<SkillSlotView>();
    [SerializeField] private List<DiceData> _specialDicePool = new List<DiceData>();
    [SerializeField] private TMP_Text _hudText;
    [SerializeField] private TMP_Text _resultText;

    private List<int> _currentDiceIds = new List<int>();
    private string _lastActionLog = "주사위를 실제 SkillSlotView에 드래그해 보세요!";

    // BattleController 수정 없이 아군 HP/방어도/슬롯 상태를 표시하기 위한 테스트용 캐시
    private BattleUnit _trackedPlayerUnit;
    private PartyMember _trackedPartyMember;
    private int _prevPlayerHp = -1;
    private int _prevPlayerBlock = -1;
    private int _prevEnemyHp = -1;
    private int _prevEnemyBlock = -1;

    // 에디터 씬 생성기에서 참조 연결
    public void Setup(
        BattleController battleController,
        DiceManager diceManager,
        ItemManager itemManager,
        EnemyController enemyController,
        BattleSetup battleSetup,
        List<SkillSlotView> skillSlotViews,
        List<DiceData> specialDicePool,
        TMP_Text hudText,
        TMP_Text resultText)
    {
        _battleController = battleController;
        _diceManager = diceManager;
        _itemManager = itemManager;
        _enemyController = enemyController;
        _battleSetup = battleSetup;
        _skillSlotViews = skillSlotViews;
        _specialDicePool = specialDicePool;
        _hudText = hudText;
        _resultText = resultText;
    }

    private void OnEnable()
    {
        if (_battleController != null)
        {
            _battleController.BattleEnded += HandleBattleEnded;
        }

        if (_diceManager != null)
        {
            _diceManager.OnDiceRolled += HandleDiceRolled;
            _diceManager.OnDiceAdded += HandleDiceAdded;
            _diceManager.OnDiceCleared += HandleDiceCleared;
        }

        if (_itemManager != null)
        {
            _itemManager.OnItemUsed += HandleItemUsed;
        }
    }

    private void OnDisable()
    {
        if (_battleController != null)
        {
            _battleController.BattleEnded -= HandleBattleEnded;
        }

        if (_diceManager != null)
        {
            _diceManager.OnDiceRolled -= HandleDiceRolled;
            _diceManager.OnDiceAdded -= HandleDiceAdded;
            _diceManager.OnDiceCleared -= HandleDiceCleared;
        }

        if (_itemManager != null)
        {
            _itemManager.OnItemUsed -= HandleItemUsed;
        }
    }

    private void Start()
    {
        if (_resultText != null)
        {
            _resultText.text = "";
        }

        if (_battleController != null && _battleSetup != null)
        {
            _battleController.Initialize(_battleSetup);
            CacheTrackedPlayerUnit();
            RefreshSkillSlotViews();
            LogInitialSnapshot();
        }

        GrantStarterTestItems();
        RefreshHud();
    }

    private void Update()
    {
        CheckAndLogStatChanges();
        RefreshSkillSlotViews();
        RefreshHud();
    }

    // 턴 종료 버튼 연결
    public void OnClickEndTurn()
    {
        if (_battleController == null)
        {
            return;
        }

        if (_trackedPlayerUnit != null)
        {
            Debug.Log("[통합 테스트] --- 턴 종료 직전 | 아군 HP: " + _trackedPlayerUnit.CurrentHP + "/" + _trackedPlayerUnit.MaxHP
                + ", 방어도: " + _trackedPlayerUnit.Block + " ---");
        }

        _lastActionLog = "플레이어 턴 종료 -> 적 턴 실행";
        _battleController.EndPlayerTurn();

        if (_trackedPlayerUnit != null)
        {
            Debug.Log("[통합 테스트] --- 적 턴 종료 후 | 아군 HP: " + _trackedPlayerUnit.CurrentHP + "/" + _trackedPlayerUnit.MaxHP
                + ", 방어도: " + _trackedPlayerUnit.Block + " ---");
        }
    }

    // 다시 시작 버튼 연결
    public void OnClickRestart()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    // 첫 번째 활성 주사위 눈금 +1 테스트 버튼
    public void OnClickModifyPlusOne()
    {
        ModifyFirstDice(1);
    }

    // 첫 번째 활성 주사위 눈금 -1 테스트 버튼
    public void OnClickModifyMinusOne()
    {
        ModifyFirstDice(-1);
    }

    // 첫 번째 활성 주사위 리롤 테스트 버튼
    public void OnClickReroll()
    {
        if (_diceManager == null)
        {
            return;
        }

        int targetId = FindFirstActiveDiceId();
        if (targetId < 0)
        {
            _lastActionLog = "리롤할 주사위가 없습니다.";
            return;
        }

        if (_diceManager.RerollDice(targetId))
        {
            Dice dice;
            if (_diceManager.TryGetDice(targetId, out dice))
            {
                _lastActionLog = "주사위(ID " + targetId + ") 리롤 -> 눈금 " + dice.GetFace();
            }
        }
    }

    // 특수 주사위 풀(기본·홀수·짝수) 굴리기 테스트 버튼
    public void OnClickRollSpecialDice()
    {
        if (_diceManager == null || _specialDicePool == null || _specialDicePool.Count == 0)
        {
            _lastActionLog = "특수 주사위 풀(DiceData)이 비어 있습니다.";
            return;
        }

        IReadOnlyList<Dice> rolled = _diceManager.RollDice(_specialDicePool);
        string summary = "";

        for (int i = 0; i < rolled.Count; i++)
        {
            Dice dice = rolled[i];
            DiceData data = dice.GetData();
            string name = "기본";
            if (data != null)
            {
                name = data.GetDiceName();
            }

            if (i > 0)
            {
                summary += ", ";
            }
            summary += name + ":" + dice.GetFace();
        }

        _lastActionLog = "특수 주사위 굴림! [" + summary + "]";
        Debug.Log("[통합 테스트] " + _lastActionLog);
    }

    // 테스트용 아이템 1개씩 보충 버튼
    public void OnClickGrantTestItems()
    {
        if (_itemManager == null)
        {
            return;
        }

        ItemDatabase database = _itemManager.GetItemDatabase();
        if (database == null)
        {
            _lastActionLog = "ItemDatabase가 연결되지 않았습니다.";
            return;
        }

        IReadOnlyList<ItemData> allItems = database.GetAllItems();
        if (allItems == null || allItems.Count == 0)
        {
            _lastActionLog = "ItemDatabase에 등록된 아이템이 없습니다.";
            return;
        }

        int addedTypes = 0;
        for (int i = 0; i < allItems.Count; i++)
        {
            ItemData item = allItems[i];
            if (item == null)
            {
                continue;
            }

            if (_itemManager.AddItem(item.GetItemId(), 1))
            {
                addedTypes++;
            }
        }

        _lastActionLog = "테스트 아이템 " + addedTypes + "종 각 +1 보충!";
        Debug.Log("[통합 테스트] " + _lastActionLog);
    }

    // 전투 시작 시 보유 아이템이 비어 있으면 DB 등록 아이템을 각 2개씩 지급
    private void GrantStarterTestItems()
    {
        if (_itemManager == null)
        {
            return;
        }

        ItemDatabase database = _itemManager.GetItemDatabase();
        if (database == null)
        {
            return;
        }

        IReadOnlyList<ItemData> allItems = database.GetAllItems();
        if (allItems == null)
        {
            return;
        }

        for (int i = 0; i < allItems.Count; i++)
        {
            ItemData item = allItems[i];
            if (item == null)
            {
                continue;
            }

            string itemId = item.GetItemId();
            if (_itemManager.GetItemCount(itemId) == 0)
            {
                _itemManager.AddItem(itemId, 2);
            }
        }
    }

    private void ModifyFirstDice(int delta)
    {
        if (_diceManager == null)
        {
            return;
        }

        int targetId = FindFirstActiveDiceId();
        if (targetId < 0)
        {
            _lastActionLog = "눈금을 변경할 주사위가 없습니다.";
            return;
        }

        if (_diceManager.ModifyDiceFace(targetId, delta))
        {
            Dice dice;
            if (_diceManager.TryGetDice(targetId, out dice))
            {
                _lastActionLog = "주사위(ID " + targetId + ") 눈금 변경 -> " + dice.GetFace();
            }
        }
    }

    // 선택된 주사위가 있으면 우선 반환하고, 없으면 첫 번째 활성 주사위 반환
    private int FindFirstActiveDiceId()
    {
        if (_diceManager != null)
        {
            int selectedId = _diceManager.GetSelectedDiceId();
            if (selectedId >= 0)
            {
                Dice selectedDice;
                if (_diceManager.TryGetDice(selectedId, out selectedDice))
                {
                    return selectedId;
                }
            }
        }

        for (int i = 0; i < _currentDiceIds.Count; i++)
        {
            int id = _currentDiceIds[i];
            Dice dice;
            if (_diceManager.TryGetDice(id, out dice))
            {
                return id;
            }
        }

        return -1;
    }

    private void HandleDiceRolled(IReadOnlyList<Dice> rolledDice)
    {
        _currentDiceIds.Clear();
        if (rolledDice == null)
        {
            return;
        }

        for (int i = 0; i < rolledDice.Count; i++)
        {
            _currentDiceIds.Add(rolledDice[i].GetId());
        }
    }

    private void HandleDiceAdded(Dice addedDice)
    {
        if (addedDice == null)
        {
            return;
        }

        int diceId = addedDice.GetId();
        if (!_currentDiceIds.Contains(diceId))
        {
            _currentDiceIds.Add(diceId);
        }
    }

    private void HandleItemUsed(ItemData itemData)
    {
        if (itemData == null || _itemManager == null)
        {
            return;
        }

        int remaining = _itemManager.GetItemCount(itemData.GetItemId());
        _lastActionLog = "아이템 사용! [" + itemData.GetItemName() + "] (남은 개수: x" + remaining + ")";
        Debug.Log("[통합 테스트] " + _lastActionLog);
    }

    private void HandleDiceCleared()
    {
        _currentDiceIds.Clear();
    }

    private void HandleBattleEnded(BattleResult result)
    {
        if (_resultText == null)
        {
            return;
        }

        if (result == BattleResult.Victory)
        {
            _resultText.text = "전투 승리! (Victory)";
            _resultText.color = new Color(0.4f, 1f, 0.5f, 1f);
        }
        else
        {
            _resultText.text = "전투 패배! (Defeat)";
            _resultText.color = new Color(1f, 0.4f, 0.4f, 1f);
        }
    }

    // BattleController의 private playerParty에서 첫 번째 아군 BattleUnit을 읽기 전용으로 참조
    private void CacheTrackedPlayerUnit()
    {
        if (_battleController == null)
        {
            return;
        }

        FieldInfo field = typeof(BattleController).GetField(
            "playerParty",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        if (field == null)
        {
            return;
        }

        List<(BattleUnit Unit, PartyMember Member)> party =
            field.GetValue(_battleController) as List<(BattleUnit Unit, PartyMember Member)>;

        if (party != null && party.Count > 0)
        {
            _trackedPlayerUnit = party[0].Unit;
            _trackedPartyMember = party[0].Member;
        }
    }

    // 실제 PartyMember의 SkillSlot 상태를 김후목 님의 SkillSlotView에 반영
    private void RefreshSkillSlotViews()
    {
        if (_trackedPartyMember == null || _skillSlotViews == null)
        {
            return;
        }

        for (int i = 0; i < _skillSlotViews.Count; i++)
        {
            SkillSlotView view = _skillSlotViews[i];
            if (view == null)
            {
                continue;
            }

            if (i < _trackedPartyMember.Slots.Length)
            {
                view.Bind(_trackedPartyMember.Slots[i]);
            }
            else
            {
                view.Bind(null);
            }
        }
    }

    private void LogInitialSnapshot()
    {
        if (_trackedPlayerUnit != null)
        {
            _prevPlayerHp = _trackedPlayerUnit.CurrentHP;
            _prevPlayerBlock = _trackedPlayerUnit.Block;
            Debug.Log("[통합 테스트] 전투 시작 - 아군 HP: " + _prevPlayerHp + "/" + _trackedPlayerUnit.MaxHP
                + ", 방어도: " + _prevPlayerBlock);
        }

        if (_enemyController != null)
        {
            _prevEnemyHp = _enemyController.NowHp;
            _prevEnemyBlock = _enemyController.EnemyBlock;
            Debug.Log("[통합 테스트] 전투 시작 - 적 HP: " + _prevEnemyHp + "/" + _enemyController.MaxHp
                + ", 방어도: " + _prevEnemyBlock);
        }
    }

    // 매 프레임 아군·적의 HP와 방어도 변화를 감지해 콘솔에 출력
    private void CheckAndLogStatChanges()
    {
        if (_trackedPlayerUnit != null)
        {
            int curHp = _trackedPlayerUnit.CurrentHP;
            int curBlock = _trackedPlayerUnit.Block;

            if (curBlock != _prevPlayerBlock)
            {
                int diff = curBlock - _prevPlayerBlock;
                if (diff > 0)
                {
                    Debug.Log("[통합 테스트] 아군 방어도 획득! (+" + diff + ") -> 현재 방어도: " + curBlock
                        + " (아군 HP: " + curHp + "/" + _trackedPlayerUnit.MaxHP + ")");
                }
                else
                {
                    Debug.Log("[통합 테스트] 아군 방어도 감소/초기화 (" + diff + ") -> 현재 방어도: " + curBlock
                        + " (아군 HP: " + curHp + "/" + _trackedPlayerUnit.MaxHP + ")");
                }
                _prevPlayerBlock = curBlock;
            }

            if (curHp != _prevPlayerHp)
            {
                int diff = curHp - _prevPlayerHp;
                if (diff < 0)
                {
                    Debug.Log("[통합 테스트] 아군 피격! (HP " + diff + ") -> 현재 아군 HP: " + curHp + "/" + _trackedPlayerUnit.MaxHP
                        + " (방어도: " + curBlock + ")");
                }
                else
                {
                    Debug.Log("[통합 테스트] 아군 HP 회복 (+" + diff + ") -> 현재 아군 HP: " + curHp + "/" + _trackedPlayerUnit.MaxHP);
                }
                _prevPlayerHp = curHp;
            }
        }

        if (_enemyController != null)
        {
            int curEnemyHp = _enemyController.NowHp;
            int curEnemyBlock = _enemyController.EnemyBlock;

            if (curEnemyBlock != _prevEnemyBlock)
            {
                int diff = curEnemyBlock - _prevEnemyBlock;
                Debug.Log("[통합 테스트] 적 방어도 변경 (" + diff + ") -> 현재 적 방어도: " + curEnemyBlock);
                _prevEnemyBlock = curEnemyBlock;
            }

            if (curEnemyHp != _prevEnemyHp)
            {
                int diff = curEnemyHp - _prevEnemyHp;
                Debug.Log("[통합 테스트] 적 피격! (HP " + diff + ") -> 남은 적 HP: " + curEnemyHp + "/" + _enemyController.MaxHp
                    + " (방어도: " + curEnemyBlock + ")");
                _prevEnemyHp = curEnemyHp;
            }
        }
    }

    private void RefreshHud()
    {
        if (_hudText == null)
        {
            return;
        }

        string stateName = "None";
        if (_battleController != null)
        {
            stateName = _battleController.State.ToString();
        }

        string playerInfo = "아군 정보 없음";
        if (_trackedPlayerUnit != null)
        {
            playerInfo = "아군 HP: " + _trackedPlayerUnit.CurrentHP + " / " + _trackedPlayerUnit.MaxHP
                + " (방어도: " + _trackedPlayerUnit.Block + ")";
        }

        string enemyInfo = "적 정보 없음";
        if (_enemyController != null)
        {
            enemyInfo = "적 HP: " + _enemyController.NowHp + " / " + _enemyController.MaxHp
                + " (방어도: " + _enemyController.EnemyBlock + ")";
        }

        _hudText.text = "[통합 테스트] " + stateName + " | " + playerInfo + " | " + enemyInfo + "\n" + _lastActionLog;
    }
}
