using System;
using System.Collections.Generic;
using UnityEngine;
using OZGL.Progression;
using Cysharp.Threading.Tasks;
using System.Threading;

public class BattleController : MonoBehaviour
{
    [SerializeField] private BattleEntryPoint battleEntryPoint;
    [SerializeField] private EnemyController enemyController;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private DebuffSettingsData debuffSettings;
    [SerializeField] private DiceManager diceManager;
    [SerializeField] private DiceTrayUI diceTrayUI;
    [SerializeField] private PartyPanelView skillPanel;
    [SerializeField] private CharacterView[] characterViews;

    private readonly List<(BattleUnit Unit, PartyMember Member)> playerParty = new();
    private readonly List<EnemyController> enemies = new();
    private readonly Dictionary<EnemyController, BattleUnit> enemyUnits = new();
    private readonly List<(EnemyController Enemy, EnemyIntent Intent)> enemyIntents = new();
    private readonly EnemyMarks enemyMarks = new();
    private BattleEnemyTurnHandler enemyTurnHandler;

    private IReadOnlyList<RunPartyMember> runParty;
    private int turnNumber;
    private int currentPlayerIndex = -1;
    private bool isResolvingSkill;
    private CancellationTokenSource enemyTurnCancellation;

    public BattleState State { get; private set; } = BattleState.None;

    public event Action<BattleResult> BattleEnded;
    public event Action<int> PlayerDamagePreviewChanged;

    public void GetPlayerDamagePreviews(EnemyIntent intent, List<BattleUnit.DamagePreview> results)
    {
        if (results == null)
        {
            return;
        }

        results.Clear();

        if (State == BattleState.None || State == BattleState.Finished || intent.type != EnemyActionType.Attack || intent.count < 1)
        {
            return;
        }

        foreach (var player in playerParty)
        {
            BattleUnit unit = player.Unit;

            if (unit.IsDead || (intent.targetType != EnemyTargetType.All && unit.Id != intent.targetId))
            {
                continue;
            }

            results.Add(unit.PreviewDamage((int)intent.value, intent.count));
        }
    }

    private void HandlePlayerDamagePreviewChanged(int targetId)
    {
        PlayerDamagePreviewChanged?.Invoke(targetId);
    }

    private void UnsubscribePlayers()
    {
        foreach (var player in playerParty)
        {
            player.Unit.DamagePreviewChanged -= HandlePlayerDamagePreviewChanged;
        }
    }

    private void Start()
    {
        if (battleEntryPoint == null)
        {
            Debug.LogError("BattleEntryPoint가 연결되지 않았습니다.");
            return;
        }

        Initialize(battleEntryPoint.Setup);
    }

    public void Initialize(BattleSetup setup)
    {
        if (State != BattleState.None)
        {
            return;
        }

        if (setup == null || setup.Player == null || diceManager == null || diceTrayUI == null)
        {
            Debug.LogError("전투 초기화 데이터가 연결되지 않았습니다.");
            return;
        }

        if (setup.Encounter != null)
        {
            RunData run = RunManager.Current;

            if (run == null || run.Stage == null || run.StageResult.HasValue || run.CurrentNodeId is not int nodeId || run.Stage.GetNode(nodeId)?.Encounter != setup.Encounter)
            {
                Debug.LogError("현재 전투 노드와 BattleSetup을 확인하세요.");
                return;
            }

            if (run.PartyMembers.Count == 0 || run.PartyMembers[0].Data != setup.Player)
            {
                Debug.LogError("전투 시작 정보와 출전 파티가 일치하지 않습니다.");
                return;
            }

            runParty = run.PartyMembers;
        }
        else
        {
            runParty = null;

            if (!setup.IsConfigured || enemyController == null || !enemyController.isActiveAndEnabled)
            {
                Debug.LogError("단일 전투 설정과 적을 확인하세요.");
                return;
            }

            if (enemyController.GetUnitData().maxHp != setup.Enemy.maxHp)
            {
                Debug.LogError("BattleSetup과 몬스터의 최대 HP가 일치하지 않습니다.");
                return;
            }
        }

        if (!TryCreatePlayers(setup, out var players))
        {
            return;
        }

        if (setup.Encounter != null)
        {
            InitializeBattleFromEncounter(players, setup.Encounter);
            return;
        }

        InitializeBattle(players, new[] { enemyController });
    }

    private bool TryCreatePlayers(BattleSetup setup, out List<(BattleUnit Unit, PartyMember Member)> players)
    {
        players = new();
        int count = runParty == null ? 1 : runParty.Count;

        if (count > 1 && skillPanel == null)
        {
            Debug.LogError("파티 전투에 사용할 스킬 패널이 연결되지 않았습니다.");
            return false;
        }

        for (int i = 0; i < count; i++)
        {
            CharacterData characterData = runParty == null ? setup.Player : runParty[i].Data;
            int currentHp = runParty == null ? setup.PlayerCurrentHp : runParty[i].CurrentHp;

            if (characterData == null || characterData.maxHp <= 0 || characterData.startingSkills == null || currentHp < 0 || currentHp > characterData.maxHp)
            {
                Debug.LogError($"유효하지 않은 아군 데이터 (ID {i})");
                return false;
            }

            BattleUnit player = new BattleUnit(i, characterData.maxHp, currentHp, 0, 0f, 1f);
            player.InitializeDebuffs(debuffSettings);

            PartyMember member = new PartyMember(characterData, i);
            member.CurrentHp = player.CurrentHP;

            players.Add((player, member));
        }

        if (players.TrueForAll(player => player.Unit.IsDead))
        {
            Debug.LogError("전투에 참여할 수 있는 아군이 없습니다.");
            return false;
        }

        return true;
    }

    private void InitializeBattleFromEncounter(IReadOnlyList<(BattleUnit Unit, PartyMember Member)> players, EnemyEncounterData encounter)
    {
        if (enemySpawner == null || !enemySpawner.isActiveAndEnabled)
        {
            Debug.LogError("활성화된 EnemySpawner를 연결하세요.");
            return;
        }

        List<EnemyController> spawnedEnemies = new();

        if (!enemySpawner.TrySpawn(encounter, spawnedEnemies))
        {
            Debug.LogError("적 생성 실패");
            return;
        }

        List<(int Position, EnemyController Enemy)> formation = new();

        for (int i = 0; i < spawnedEnemies.Count; i++)
        {
            formation.Add((encounter.enemySpawnDatas[i].posIndex, spawnedEnemies[i]));
        }

        formation.Sort((a, b) => a.Position.CompareTo(b.Position));

        for (int i = 0; i < formation.Count; i++)
        {
            spawnedEnemies[i] = formation[i].Enemy;
        }

        InitializeBattle(players, spawnedEnemies);

        if (State == BattleState.None)
        {
            enemySpawner.DespawnAll();
        }
    }

    private void InitializeBattle(IReadOnlyList<(BattleUnit Unit, PartyMember Member)> players, IReadOnlyList<EnemyController> enemyControllers)
    {
        if (State != BattleState.None && State != BattleState.Finished)
        {
            return;
        }

        if (players == null || enemyControllers == null || players.Count == 0 || enemyControllers.Count == 0)
        {
            Debug.LogError("유효하지 않은 전투 구성");
            return;
        }

        if (!TryValidatePlayers(players, out var unitIds))
        {
            return;
        }

        if (!TryCreateEnemyUnits(enemyControllers, unitIds, out var initialEnemyUnits))
        {
            return;
        }

        State = BattleState.Initializing;

        enemyMarks.Clear();
        playerParty.Clear();
        playerParty.AddRange(players);

        foreach (var player in playerParty)
        {
            player.Unit.DamagePreviewChanged += HandlePlayerDamagePreviewChanged;
        }

        enemies.Clear();
        enemies.AddRange(enemyControllers);

        enemyUnits.Clear();

        foreach (var entry in initialEnemyUnits)
        {
            enemyUnits.Add(entry.Key, entry.Value);
        }

        enemyIntents.Clear();
        enemyTurnHandler = new BattleEnemyTurnHandler(playerParty, enemyUnits, enemyIntents, debuffSettings, () => State, SyncAndCheckBattleEnd);

        foreach (EnemyController enemy in enemies)
        {
            enemy.OnIntentRefreshRequested += enemyTurnHandler.HandleIntentRefreshRequested;
            enemy.OnDeathCompleted += UnsubscribeEnemy;
        }

        turnNumber = 0;
        currentPlayerIndex = -1;
        isResolvingSkill = false;

        diceTrayUI.SetTryUseSkillHandler(TryUseSkill);

        diceManager.ClearDice();

        InitializeCharacterViews();

        StartPlayerTurn();

        if (State == BattleState.Initializing)
        {
            UnsubscribePlayers();
            UnsubscribeEnemies();
            enemyIntents.Clear();
            enemyUnits.Clear();
            enemies.Clear();
            playerParty.Clear();
            State = BattleState.None;
        }
    }

    private static bool TryValidatePlayers(IReadOnlyList<(BattleUnit Unit, PartyMember Member)> players, out HashSet<int> unitIds)
    {
        unitIds = new();
        HashSet<int> slotIds = new();

        foreach (var player in players)
        {
            if (player.Unit == null || player.Member == null)
            {
                Debug.LogError("유효하지 않은 아군 전투 데이터");
                return false;
            }

            if (!unitIds.Add(player.Unit.Id))
            {
                Debug.LogError("중복된 아군 유닛 ID");
                return false;
            }

            foreach (SkillSlot slot in player.Member.Slots)
            {
                if (slot == null || !slotIds.Add(slot.SlotId))
                {
                    Debug.LogError("유효하지 않거나 중복된 스킬 슬롯");
                    return false;
                }
            }
        }

        return true;
    }

    private static bool TryCreateEnemyUnits(IReadOnlyList<EnemyController> enemyControllers, HashSet<int> unitIds, out Dictionary<EnemyController, BattleUnit> initialEnemyUnits)
    {
        initialEnemyUnits = new();
        int nextEnemyId = 0;

        foreach (EnemyController enemy in enemyControllers)
        {
            if (enemy == null || initialEnemyUnits.ContainsKey(enemy))
            {
                Debug.LogError("유효하지 않거나 중복된 적 전투 데이터");
                return false;
            }

            EnemyUnitState enemyState = enemy.GetUnitData();

            if (enemyState.maxHp <= 0 || enemyState.nowHp <= 0 || enemyState.nowHp > enemyState.maxHp || enemyState.block < 0)
            {
                Debug.LogError("유효하지 않은 적 초기 능력치");
                return false;
            }

            while (unitIds.Contains(nextEnemyId))
            {
                nextEnemyId++;
            }

            BattleUnit unit = new BattleUnit(nextEnemyId, enemyState.maxHp, enemyState.nowHp, enemyState.block, enemyState.attackBonus, enemyState.damageTakenMultiplier);

            initialEnemyUnits.Add(enemy, unit);
            unitIds.Add(nextEnemyId);

            nextEnemyId++;
        }

        return true;
    }

    private void UnsubscribeEnemy(EnemyController enemy)
    {
        if (enemy == null)
        {
            return;
        }

        enemy.OnIntentRefreshRequested -= enemyTurnHandler.HandleIntentRefreshRequested;
        enemy.OnDeathCompleted -= UnsubscribeEnemy;
    }

    private void UnsubscribeEnemies()
    {
        foreach (EnemyController enemy in enemies)
        {
            UnsubscribeEnemy(enemy);
        }
    }

    private void OnDestroy()
    {
        UnsubscribePlayers();
        UnsubscribeEnemies();
    }

    private void StartPlayerTurn()
    {
        turnNumber++;

        if (!enemyTurnHandler.PrepareEnemyIntents(enemies))
        {
            return;
        }

        foreach (var player in playerParty)
        {
            if (player.Unit.IsDead)
            {
                continue;
            }

            player.Unit.ResetBlock();

            player.Member.ResetAllSlots();
        }

        TryStartCharacterTurn(0);
    }

    private bool TryStartCharacterTurn(int startIndex)
    {
        for (int i = startIndex; i < playerParty.Count; i++)
        {
            if (playerParty[i].Unit.IsDead)
            {
                continue;
            }

            currentPlayerIndex = i;
            RefreshSkillPanel();
            diceManager.RollDice(3);

            State = BattleState.PlayerTurn;
            return true;
        }

        return false;
    }

    private void RefreshSkillPanel()
    {
        if (skillPanel == null || currentPlayerIndex < 0 || currentPlayerIndex >= playerParty.Count)
        {
            return;
        }

        var player = playerParty[currentPlayerIndex];

        skillPanel.Show(player.Member.Data, player.Unit.CurrentHP, player.Member.Slots);
    }

    private void InitializeCharacterViews()
    {
        if (characterViews == null)
        {
            return;
        }

        for (int i = 0; i < characterViews.Length; i++)
        {
            CharacterView view = characterViews[i];

            if (view == null)
            {
                continue;
            }

            if (i >= playerParty.Count)
            {
                view.gameObject.SetActive(false);
                continue;
            }

            var player = playerParty[i];

            view.gameObject.SetActive(true);

            if (player.Member.Data.portrait != null)
            {
                view.SetPortrait(player.Member.Data.portrait);
            }

            view.SetHp(player.Unit.CurrentHP, player.Unit.MaxHP);
        }
    }

    private void RefreshCharacterHp()
    {
        if (characterViews == null)
        {
            return;
        }

        for (int i = 0; i < playerParty.Count && i < characterViews.Length; i++)
        {
            CharacterView view = characterViews[i];

            if (view == null)
            {
                continue;
            }

            BattleUnit unit = playerParty[i].Unit;

            view.SetHp(unit.CurrentHP, unit.MaxHP);
        }
    }

    public bool TryUseSkill(int dieId, int slotId)
    {
        if (State != BattleState.PlayerTurn || isResolvingSkill || currentPlayerIndex < 0 || currentPlayerIndex >= playerParty.Count)
        {
            return false;
        }

        if (!diceManager.TryGetDice(dieId, out Dice dice))
        {
            return false;
        }

        isResolvingSkill = true;

        try
        {
            EnemyController enemy = BattleTargetResolver.GetLivingEnemy(enemies, enemyUnits, EnemyTargetType.Front);
            BattleUnit target = enemy != null ? enemyUnits[enemy] : null;

            if (!BattleSkillResolver.TryUseSkill(playerParty[currentPlayerIndex], dice.GetFace(), slotId, target, enemyMarks, out SkillEffectType appliedType))
            {
                return false;
            }

            if (appliedType == SkillEffectType.Attack && (target.CurrentHP != enemy.NowHp || target.Block != enemy.EnemyBlock))
            {
                SyncEnemyState(enemy);

                if (!target.IsDead && enemy != null)
                {
                    enemy.RefreshPhase();
                }
            }
            else if (appliedType == SkillEffectType.Heal)
            {
                RefreshCharacterHp();
            }

            RefreshSkillPanel();
            diceManager.ConsumeDice(dieId);

            CheckBattleEnd();

            return true;
        }
        finally
        {
            isResolvingSkill = false;
        }
    }

    private bool TryAttackFrontEnemy(int damage)
    {
        EnemyController enemy = BattleTargetResolver.GetLivingEnemy(enemies, enemyUnits, EnemyTargetType.Front);

        if (enemy == null || damage < 0 || !enemyUnits.TryGetValue(enemy, out BattleUnit target) || target.IsDead)
        {
            return false;
        }

        if (damage == 0)
        {
            return true;
        }

        target.TakeDamage(damage);

        SyncEnemyState(enemy);

        if (!target.IsDead && enemy != null)
        {
            enemy.RefreshPhase();
        }

        return true;
    }

    private void SyncEnemyState(EnemyController enemy)
    {
        if (enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit unit))
        {
            return;
        }

        EnemyUnitState enemyState = enemy.GetUnitData();

        enemyState.maxHp = unit.MaxHP;
        enemyState.nowHp = unit.CurrentHP;
        enemyState.block = unit.Block;
        enemyState.attackBonus = unit.AttackBonus;
        enemyState.damageTakenMultiplier = unit.DamageTakenMultiplier;

        enemy.ApplyUnitState(enemyState);
    }

    public void EndPlayerTurn()
    {
        if (State != BattleState.PlayerTurn || isResolvingSkill || currentPlayerIndex < 0)
        {
            return;
        }

        if (enemyTurnHandler.NeedsIntentRefresh && !enemyTurnHandler.PrepareEnemyIntents(enemies))
        {
            return;
        }

        playerParty[currentPlayerIndex].Unit.EndPlayerTurnDebuffs();

        int nextIndex = currentPlayerIndex + 1;
        currentPlayerIndex = -1;

        diceManager.ClearDice();

        if (CheckBattleEnd())
        {
            return;
        }

        if (TryStartCharacterTurn(nextIndex))
        {
            return;
        }

        StartEnemyTurn().Forget();
    }

    private async UniTask StartEnemyTurn()
    {
        State = BattleState.EnemyTurn;

        enemyTurnCancellation = enemyTurnCancellation.LinkToken(destroyCancellationToken);

        CancellationToken ctk = enemyTurnCancellation.Token;

        try
        {
            if (!await enemyTurnHandler.ExecuteAsync(ctk))
            {
                return;
            }
        }
        catch (OperationCanceledException) when (ctk.IsCancellationRequested)
        {
            return;
        }
        finally
        {
            enemyTurnCancellation = enemyTurnCancellation.RemoveToken();
        }

        EndEnemyTurn();
    }

    private bool SyncAndCheckBattleEnd(EnemyController enemy)
    {
        SyncEnemyState(enemy);

        foreach (var player in playerParty)
        {
            player.Member.CurrentHp = player.Unit.CurrentHP;
        }

        RefreshCharacterHp();
        return CheckBattleEnd();
    }

    private void EndEnemyTurn()
    {
        if (State != BattleState.EnemyTurn)
        {
            return;
        }

        if (CheckBattleEnd())
        {
            return;
        }

        foreach (var player in playerParty)
        {
            player.Unit.EndEnemyTurnDebuffs();
        }

        enemyMarks.TickEnemyTurn();
        StartPlayerTurn();
    }

    private bool CheckBattleEnd()
    {
        if (State != BattleState.PlayerTurn && State != BattleState.EnemyTurn)
        {
            return false;
        }

        if (playerParty.TrueForAll(player => player.Unit.IsDead))
        {
            FinishBattle(BattleResult.Defeat);
            return true;
        }

        if (enemies.TrueForAll(enemy => enemyUnits[enemy].IsDead))
        {
            FinishBattle(BattleResult.Victory);
            return true;
        }

        return false;
    }

    private void FinishBattle(BattleResult result)
    {
        if (State != BattleState.PlayerTurn && State != BattleState.EnemyTurn)
        {
            return;
        }

        State = BattleState.Finished;
        currentPlayerIndex = -1;
        UnsubscribePlayers();
        UnsubscribeEnemies();

        foreach (EnemyController enemy in enemies)
        {
            if (enemy == null)
            {
                continue;
            }

            enemy.ClearIntent();
            enemyMarks.Clear();
        }

        enemyIntents.Clear();

        foreach (var player in playerParty)
        {
            player.Unit.ClearDebuffs();
        }

        diceManager.ClearDice();

        if (runParty != null)
        {
            for (int i = 0; i < playerParty.Count; i++)
            {
                runParty[i].SetCurrentHp(playerParty[i].Unit.CurrentHP);
            }
        }

        BattleEnded?.Invoke(result);

        if (battleEntryPoint != null)
        {
            battleEntryPoint.ReportResult(result, playerParty[0].Unit.CurrentHP);
        }
    }

#if UNITY_EDITOR
    private void OnGUI()
    {
        if (playerParty.Count == 0 || (gameObject.scene.name != "DevBattle" && gameObject.scene.name != "DevMultiBattle"))
        {
            return;
        }

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 22;

        GUI.Box(new Rect(20, 20, 500, 55 + playerParty.Count * 40), GUIContent.none);
        string activePlayer = State == BattleState.PlayerTurn && currentPlayerIndex >= 0 ? $"P{currentPlayerIndex + 1}" : "";

        GUI.Label(new Rect(35, 30, 470, 35), $"Round {turnNumber}  {State}  {activePlayer}", style);

        for (int i = 0; i < playerParty.Count; i++)
        {
            BattleUnit unit = playerParty[i].Unit;
            string status = unit.IsDead ? "Dead" : $"HP {unit.CurrentHP}/{unit.MaxHP}  Block {unit.Block}  Weak {unit.WeakTurns}  Vuln {unit.VulnerableTurns}";

            GUI.Label(new Rect(35, 70 + i * 40, 470, 35), $"P{i + 1}  {status}", style);
        }
    }
#endif
}