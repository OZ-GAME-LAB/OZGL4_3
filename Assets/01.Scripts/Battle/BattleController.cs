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
    [SerializeField] private DiceManager diceManager;
    [SerializeField] private DiceTrayUI diceTrayUI;
    [SerializeField] private PartyPanelView skillPanel;

#if UNITY_EDITOR
    [SerializeField] private EnemySpawner devEnemySpawner;
    [SerializeField] private EnemyEncounterData devEncounter;
    [SerializeField] private CharacterData devSecondPlayer;
#endif

    private readonly List<(BattleUnit Unit, PartyMember Member)> playerParty = new();
    private readonly List<EnemyController> enemies = new();
    private readonly Dictionary<EnemyController, BattleUnit> enemyUnits = new();
    private readonly List<(EnemyController Enemy, EnemyIntent Intent)> enemyIntents = new();

    private int turnNumber;
    private int currentPlayerIndex = -1;
    private bool isResolvingSkill;
    private bool needsIntentRefresh;
    private CancellationTokenSource enemyTurnCancellation;

    public BattleState State { get; private set; } = BattleState.None;

    public event Action<BattleResult> BattleEnded;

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

#if UNITY_EDITOR
        if (gameObject.scene.name == "DevMultiBattle")
        {
            if (setup == null || setup.Player == null)
            {
                Debug.LogError("BattleEntryPoint의 Editor Test Setup을 확인하세요.");
                return;
            }

            CharacterData[] characters = devSecondPlayer == null ? new[] { setup.Player } : new[] { setup.Player, devSecondPlayer };

            InitializeBattleFromEncounter(characters, devEnemySpawner, devEncounter);
            return;
        }
#endif

        if (setup == null || !setup.IsConfigured || enemyController == null || diceManager == null || diceTrayUI == null)
        {
            Debug.LogError("전투 초기화 데이터가 연결되지 않았습니다.");
            return;
        }

        EnemyUnitState enemyState = enemyController.GetUnitData();

        if (enemyState.maxHp <= 0 || enemyState.nowHp <= 0)
        {
            Debug.LogError("유효하지 않은 적 전투 데이터");
            return;
        }

        if (enemyState.maxHp != setup.Enemy.maxHp)
        {
            Debug.LogError("BattleSetup과 몬스터의 최대 HP가 일치하지 않습니다.");
            return;
        }

        InitializeBattleFromCharacters(new[] { setup.Player }, new[] { enemyController });
    }

    private void InitializeBattleFromEncounter(IReadOnlyList<CharacterData> characters, EnemySpawner spawner, EnemyEncounterData encounter)
    {
        if (State != BattleState.None)
        {
            return;
        }

        if (spawner == null || encounter == null || diceManager == null || diceTrayUI == null)
        {
            Debug.LogError("전투 생성에 필요한 참조가 연결되지 않았습니다.");
            return;
        }

        if (characters == null || characters.Count == 0)
        {
            Debug.LogError("유효하지 않은 아군 구성");
            return;
        }

        List<EnemyController> spawnedEnemies = new();

        if (!spawner.TrySpawn(encounter, spawnedEnemies))
        {
            Debug.LogError("적 생성 실패");
            return;
        }

        // TrySpawn은 엔카운터의 등록 순서로 반환한다. 원본 데이터는 변경하지 않는다.
        List<(int Position, EnemyController Enemy)> formation = new();

        for (int i = 0; i < spawnedEnemies.Count; i++)
        {
            formation.Add((encounter.enemySpawnDatas[i].posIndex, spawnedEnemies[i]));
        }

        // 임시로 posIndex가 작은 적부터 전열에 배치한다.
        formation.Sort((a, b) => a.Position.CompareTo(b.Position));

        for (int i = 0; i < formation.Count; i++)
        {
            spawnedEnemies[i] = formation[i].Enemy;
        }

        InitializeBattleFromCharacters(characters, spawnedEnemies);

        if (State == BattleState.None)
        {
            spawner.DespawnAll();
        }
    }

    private void InitializeBattleFromCharacters(IReadOnlyList<CharacterData> characters, IReadOnlyList<EnemyController> enemyControllers)
    {
        if (characters == null || characters.Count == 0)
        {
            Debug.LogError("유효하지 않은 아군 구성");
            return;
        }

        List<(BattleUnit Unit, PartyMember Member)> players = new();

        for (int i = 0; i < characters.Count; i++)
        {
            CharacterData characterData = characters[i];

            if (characterData == null || characterData.maxHp <= 0 || characterData.startingSkills == null)
            {
                Debug.LogError("유효하지 않은 캐릭터 데이터");
                return;
            }

            BattleUnit player = new BattleUnit(i, characterData.maxHp);
            PartyMember member = new PartyMember(characterData, i);

            players.Add((player, member));
        }

        InitializeBattle(players, enemyControllers);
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

        HashSet<int> unitIds = new();
        HashSet<int> slotIds = new();
        Dictionary<EnemyController, BattleUnit> initialEnemyUnits = new();

        foreach (var player in players)
        {
            if (player.Unit == null || player.Member == null || player.Unit.IsDead)
            {
                Debug.LogError("유효하지 않은 아군 전투 데이터");
                return;
            }

            if (!unitIds.Add(player.Unit.Id))
            {
                Debug.LogError("중복된 아군 유닛 ID");
                return;
            }

            foreach (SkillSlot slot in player.Member.Slots)
            {
                if (slot == null || !slotIds.Add(slot.SlotId))
                {
                    Debug.LogError("유효하지 않거나 중복된 스킬 슬롯");
                    return;
                }
            }
        }

        int nextEnemyId = 0;

        foreach (EnemyController enemy in enemyControllers)
        {
            if (enemy == null || initialEnemyUnits.ContainsKey(enemy))
            {
                Debug.LogError("유효하지 않거나 중복된 적 전투 데이터");
                return;
            }

            EnemyUnitState enemyState = enemy.GetUnitData();

            if (enemyState.maxHp <= 0 || enemyState.nowHp <= 0 || enemyState.nowHp > enemyState.maxHp || enemyState.block < 0)
            {
                Debug.LogError("유효하지 않은 적 초기 능력치");
                return;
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

        State = BattleState.Initializing;

        playerParty.Clear();
        playerParty.AddRange(players);

        enemies.Clear();
        enemies.AddRange(enemyControllers);

        enemyUnits.Clear();

        foreach (var entry in initialEnemyUnits)
        {
            enemyUnits.Add(entry.Key, entry.Value);
        }

        enemyIntents.Clear();
        needsIntentRefresh = false;

        foreach (EnemyController enemy in enemies)
        {
            enemy.OnIntentRefreshRequested += HandleIntentRefreshRequested;
            enemy.OnDeathCompleted += UnsubscribeEnemy;
        }

        turnNumber = 0;
        currentPlayerIndex = -1;
        isResolvingSkill = false;

        diceTrayUI.SetTryUseSkillHandler(TryUseSkill);

        diceManager.ClearDice();

        StartPlayerTurn();

        if (State == BattleState.Initializing)
        {
            UnsubscribeEnemies();
            enemyIntents.Clear();
            enemyUnits.Clear();
            enemies.Clear();
            playerParty.Clear();
            State = BattleState.None;
        }
    }

    private void UnsubscribeEnemy(EnemyController enemy)
    {
        if (enemy == null)
        {
            return;
        }

        enemy.OnIntentRefreshRequested -= HandleIntentRefreshRequested;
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
        UnsubscribeEnemies();
    }

    private void StartPlayerTurn()
    {
        turnNumber++;

        if (!PrepareEnemyIntents())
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

            diceManager.RollDice(3);

            currentPlayerIndex = i;
            RefreshSkillPanel();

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

    private bool PrepareEnemyIntents()
    {
        enemyIntents.Clear();

        BattleUnit target = GetFrontLivingPlayer();

        if (target == null)
        {
            Debug.LogError("유효한 적 공격 대상을 결정할 수 없습니다.");
            return false;
        }

        foreach (EnemyController enemy in enemies)
        {
            if (enemyUnits[enemy].IsDead)
            {
                continue;
            }

            if (enemy == null)
            {
                Debug.LogError("생존한 적의 오브젝트가 존재하지 않습니다.");
                return false;
            }

            if (!TryReadEnemyIntent(enemy, target.Id, out EnemyIntent intent))
            {
                enemy.ClearIntent();
                return false;
            }

            enemyIntents.Add((enemy, intent));
        }

        foreach (var entry in enemyIntents)
        {
            entry.Enemy.ShowIntent(entry.Intent);
        }

        needsIntentRefresh = false;
        return true;
    }

    private bool TryReadEnemyIntent(EnemyController enemy, int targetId, out EnemyIntent intent)
    {
        if (!enemy.TryGetIntent(enemy.TurnNumber, targetId, out intent) || !IsValidEnemyIntent(intent, targetId))
        {
            Debug.LogError($"적 행동 정보 조회 실패 ({enemy.name})");
            return false;
        }

        return true;
    }

    private void HandleIntentRefreshRequested(EnemyController enemy)
    {
        if (State != BattleState.PlayerTurn || enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit unit) || unit.IsDead)
        {
            return;
        }

        BattleUnit target = GetFrontLivingPlayer();
        int index = enemyIntents.FindIndex(entry => entry.Enemy == enemy);

        if (index < 0 || target == null || !TryReadEnemyIntent(enemy, target.Id, out EnemyIntent intent))
        {
            if (index >= 0)
            {
                enemyIntents.RemoveAt(index);
            }

            enemy.ClearIntent();
            needsIntentRefresh = true;
            return;
        }

        enemyIntents[index] = (enemy, intent);
        enemy.ShowIntent(intent);
    }

    private bool IsValidEnemyIntent(EnemyIntent intent, int targetId)
    {
        if (intent.value < 0f || float.IsNaN(intent.value) || float.IsInfinity(intent.value))
        {
            return false;
        }

        switch (intent.type)
        {
            case EnemyActionType.Attack:
                return intent.targetId == targetId && intent.count > 0;

            case EnemyActionType.Defend:
            case EnemyActionType.Buff:
            case EnemyActionType.Stunned:
                return true;

            default:
                return false;
        }
    }

    private BattleUnit GetLivingPlayerById(int unitId)
    {
        foreach (var player in playerParty)
        {
            if (player.Unit.Id != unitId || player.Unit.IsDead)
            {
                continue;
            }

            return player.Unit;
        }

        return null;
    }

    private BattleUnit GetFrontLivingPlayer()
    {
        foreach (var player in playerParty)
        {
            if (player.Unit.IsDead)
            {
                continue;
            }

            return player.Unit;
        }

        return null;
    }

    private BattleUnit GetRearLivingPlayer()
    {
        for (int i = playerParty.Count - 1; i >= 0; i--)
        {
            BattleUnit player = playerParty[i].Unit;

            if (player.IsDead)
            {
                continue;
            }

            return player;
        }

        return null;
    }

    private EnemyController GetFrontLivingEnemy()
    {
        foreach (EnemyController enemy in enemies)
        {
            if (enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit unit) || unit.IsDead)
            {
                continue;
            }

            return enemy;
        }

        return null;
    }

    private EnemyController GetRearLivingEnemy()
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            EnemyController enemy = enemies[i];

            if (enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit unit) || unit.IsDead)
            {
                continue;
            }

            return enemy;
        }

        return null;
    }

    public bool TryUseSkill(int dieId, int slotId)
    {
        if (State != BattleState.PlayerTurn || isResolvingSkill || currentPlayerIndex < 0)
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
            if (!TryUseSkillWithFace(dice.GetFace(), slotId))
            {
                return false;
            }

            diceManager.ConsumeDice(dieId);

            CheckBattleEnd();

            return true;
        }
        finally
        {
            isResolvingSkill = false;
        }
    }

    private bool TryUseSkillWithFace(int face, int slotId)
    {
        if (State != BattleState.PlayerTurn || face < 1 || face > 6)
        {
            return false;
        }

        if (currentPlayerIndex < 0 || currentPlayerIndex >= playerParty.Count)
        {
            return false;
        }

        var player = playerParty[currentPlayerIndex];

        if (player.Unit.IsDead)
        {
            return false;
        }

        foreach (SkillSlot slot in player.Member.Slots)
        {
            if (slot == null || slot.SlotId != slotId)
            {
                continue;
            }

            if (!slot.TryGetEffect(face, out SkillEffect effect))
            {
                return false;
            }

            if (!ApplySkillEffect(effect, player.Unit))
            {
                return false;
            }

            slot.MarkUsed();
            RefreshSkillPanel();

            return true;
        }

        return false;
    }

    private bool ApplySkillEffect(SkillEffect effect, BattleUnit caster)
    {
        if (effect == null || effect.value <= 0 || caster == null || caster.IsDead)
        {
            return false;
        }

        switch (effect.type)
        {
            case SkillEffectType.Attack:
                return ApplyDamageToEnemy(GetFrontLivingEnemy(), effect.value);

            case SkillEffectType.Defense:
                caster.AddBlock(effect.value);
                return true;

            default:
                return false;
        }
    }

    private bool ApplyDamageToEnemy(EnemyController enemy, int damage)
    {
        if (enemy == null || damage <= 0 || !enemyUnits.TryGetValue(enemy, out BattleUnit target) || target.IsDead)
        {
            return false;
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

        if (needsIntentRefresh && !PrepareEnemyIntents())
        {
            return;
        }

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
            foreach (var entry in enemyIntents)
            {
                if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn)
                {
                    return;
                }

                if (enemyUnits[entry.Enemy].IsDead)
                {
                    continue;
                }

                bool success = await ExecuteEnemyAction(entry.Enemy, entry.Intent, ctk);

                if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn)
                {
                    return;
                }

                if (CheckBattleEnd())
                {
                    return;
                }

                if (!success)
                {
                    Debug.LogError("적 행동 실행 실패");
                    return;
                }
            }

            if (ctk.IsCancellationRequested)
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

    private async UniTask<bool> ExecuteEnemyAction(EnemyController enemy, EnemyIntent intent, CancellationToken ctk)
    {
        if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn || enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit source) || source.IsDead)
        {
            return false;
        }

        BattleUnit target = null;

        if (intent.type == EnemyActionType.Attack)
        {
            target = GetLivingPlayerById(intent.targetId);

            if (target == null)
            {
                target = GetFrontLivingPlayer();

                if (target == null)
                {
                    return false;
                }

                intent.targetId = target.Id;
                enemy.ShowIntent(intent);
            }
        }

        source.ResetBlock();

        bool success = await EnemyActionExecutor.Execute(intent, source, target, ctk);

        if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn || enemy == null)
        {
            return false;
        }

        SyncEnemyState(enemy);

        foreach (var player in playerParty)
        {
            player.Member.CurrentHp = player.Unit.CurrentHP;
        }

        if (!success)
        {
            return false;
        }

        return enemy.CompleteAction(intent.actionId);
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
        UnsubscribeEnemies();

        foreach (EnemyController enemy in enemies)
        {
            if (enemy == null)
            {
                continue;
            }

            enemy.ClearIntent();
        }

        enemyIntents.Clear();

        diceManager.ClearDice();

        BattleEnded?.Invoke(result);

        if (battleEntryPoint != null)
        {
            battleEntryPoint.ReportResult(result);
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Test Stun Front Enemy")]
    private void TestStunFrontEnemy()
    {
        if (!Application.isPlaying || gameObject.scene.name != "DevMultiBattle" || State != BattleState.PlayerTurn || isResolvingSkill || currentPlayerIndex < 0)
        {
            return;
        }

        EnemyController enemy = GetFrontLivingEnemy();

        if (enemy != null)
        {
            enemy.ApplyStun();
        }
    }
#endif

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
            string status = unit.IsDead ? "Dead" : $"HP {unit.CurrentHP}/{unit.MaxHP}  Block {unit.Block}";

            GUI.Label(new Rect(35, 70 + i * 40, 470, 35), $"ID {unit.Id}  {playerParty[i].Member.Data.characterName}  {status}", style);
        }
    }
#endif
}