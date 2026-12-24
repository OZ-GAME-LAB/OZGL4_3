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
    private readonly List<EnemyIntent> intentBuffer = new();

    private IReadOnlyList<RunPartyMember> runParty;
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

        HashSet<int> unitIds = new();
        HashSet<int> slotIds = new();
        Dictionary<EnemyController, BattleUnit> initialEnemyUnits = new();

        foreach (var player in players)
        {
            if (player.Unit == null || player.Member == null)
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

        InitializeCharacterViews();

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

    private bool PrepareEnemyIntents()
    {
        enemyIntents.Clear();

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

            if (!TryReadEnemyIntents(enemy, intentBuffer))
            {
                enemy.ClearIntent();
                enemyIntents.Clear();
                return false;
            }

            foreach (EnemyIntent intent in intentBuffer)
            {
                enemyIntents.Add((enemy, intent));
            }

            enemy.ShowIntents(intentBuffer);
        }

        needsIntentRefresh = false;
        return true;
    }

    private BattleUnit GetEnemyTarget(EnemyTargetType targetType)
    {
        switch (targetType)
        {
            case EnemyTargetType.Front:
                return GetFrontLivingPlayer();

            case EnemyTargetType.Rear:
                return GetRearLivingPlayer();

            default:
                return null;
        }
    }

    private bool TryReadEnemyIntents(EnemyController enemy, List<EnemyIntent> intents)
    {
        if (!enemy.TryGetIntents(enemy.TurnNumber, intents) || intents.Count == 0)
        {
            Debug.LogError($"적 행동 목록 조회 실패 ({enemy.name}, {enemy.TurnNumber}턴). 패턴의 Turn Actions와 대상 유형을 확인하세요.");
            return false;
        }

        for (int i = 0; i < intents.Count; i++)
        {
            EnemyIntent intent = intents[i];

            if (intent.actionId != intents[0].actionId || !IsValidEnemyIntent(intent))
            {
                Debug.LogError($"유효하지 않거나 지원하지 않는 적 행동 ({enemy.name}, {enemy.TurnNumber}턴, {i + 1}번째, {intent.type})");
                return false;
            }

            if (TargetsPlayer(intent) && intent.targetType != EnemyTargetType.All)
            {
                BattleUnit target = GetEnemyTarget(intent.targetType);

                if (target == null)
                {
                    Debug.LogError($"적 공격 대상 지정 실패 ({enemy.name}, {intent.targetType})");
                    return false;
                }

                intent.targetId = target.Id;
                intents[i] = intent;
            }
        }

        return true;
    }

    private void HandleIntentRefreshRequested(EnemyController enemy)
    {
        if (State != BattleState.PlayerTurn || enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit unit) || unit.IsDead)
        {
            return;
        }

        int index = enemyIntents.FindIndex(entry => entry.Enemy == enemy);

        if (index < 0 || !TryReadEnemyIntents(enemy, intentBuffer))
        {
            enemy.ClearIntent();
            needsIntentRefresh = true;
            return;
        }

        int end = index + 1;

        while (end < enemyIntents.Count && enemyIntents[end].Enemy == enemy)
        {
            end++;
        }

        enemyIntents.RemoveRange(index, end - index);

        foreach (EnemyIntent intent in intentBuffer)
        {
            enemyIntents.Insert(index++, (enemy, intent));
        }

        enemy.ShowIntents(intentBuffer);
    }

    private static bool TargetsPlayer(EnemyIntent intent)
    {
        return intent.type == EnemyActionType.Attack || intent.type == EnemyActionType.Debuff;
    }

    private bool IsValidEnemyIntent(EnemyIntent intent)
    {
        if (intent.value < 0f || float.IsNaN(intent.value) || float.IsInfinity(intent.value))
        {
            return false;
        }

        if (TargetsPlayer(intent) && intent.targetType != EnemyTargetType.Front && intent.targetType != EnemyTargetType.Rear && intent.targetType != EnemyTargetType.All)
        {
            return false;
        }

        switch (intent.type)
        {
            case EnemyActionType.Attack:
                return intent.count > 0;

            case EnemyActionType.Debuff:
                if (intent.debuffType != DebuffType.Vulnerable && intent.debuffType != DebuffType.Weak)
                {
                    return false;
                }

                if (intent.count != 1 || intent.value < 1f || (double)intent.value > int.MaxValue || intent.value % 1f != 0f)
                {
                    return false;
                }

                if (debuffSettings == null)
                {
                    Debug.LogError("BattleController의 Debuff Settings에 디버프 설정 에셋을 연결하세요.");
                    return false;
                }

                return true;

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

            if (!ApplySkillEffect(effect, player.Unit, player.Member))
            {
                return false;
            }

            slot.MarkUsed();
            RefreshSkillPanel();

            return true;
        }

        return false;
    }

    private bool ApplySkillEffect(SkillEffect effect, BattleUnit caster, PartyMember member)
    {
        if (effect == null || effect.value <= 0 || caster == null || caster.IsDead || member == null)
        {
            return false;
        }

        switch (effect.type)
        {
            case SkillEffectType.Attack:
                int damage = caster.GetAttackDamage(member.Buff.ApplyToAttack(effect.value));
                return ApplyDamageToEnemy(GetFrontLivingEnemy(), damage);

            case SkillEffectType.Defense:
                caster.AddBlock(effect.value);
                return true;

            case SkillEffectType.AttackBoost:
                member.Buff.AddAttackBonus(effect.value);
                return true;

            default:
                return false;
        }
    }

    private bool ApplyDamageToEnemy(EnemyController enemy, int damage)
    {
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

        if (needsIntentRefresh && !PrepareEnemyIntents())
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
            int index = 0;

            while (index < enemyIntents.Count)
            {
                if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn)
                {
                    return;
                }

                EnemyController enemy = enemyIntents[index].Enemy;
                intentBuffer.Clear();

                while (index < enemyIntents.Count && enemyIntents[index].Enemy == enemy)
                {
                    intentBuffer.Add(enemyIntents[index].Intent);
                    index++;
                }

                if (enemy == null || enemyUnits[enemy].IsDead)
                {
                    continue;
                }

                if (!await ExecuteEnemyTurn(enemy, enemyUnits[enemy], intentBuffer, ctk))
                {
                    return;
                }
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

    private async UniTask<bool> ExecuteEnemyTurn(EnemyController enemy, BattleUnit source, List<EnemyIntent> intents, CancellationToken ctk)
    {
        source.ResetBlock();

        for (int i = 0; i < intents.Count; i++)
        {
            if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn || enemy == null || source.IsDead)
            {
                return false;
            }

            EnemyIntent intent = intents[i];
            BattleUnit target = null;

            if (TargetsPlayer(intent) && intent.targetType != EnemyTargetType.All)
            {
                target = GetLivingPlayerById(intent.targetId);

                if (target == null)
                {
                    target = GetEnemyTarget(intent.targetType);

                    if (target == null)
                    {
                        Debug.LogError($"적 공격 대상 재지정 실패 ({enemy.name})");
                        return false;
                    }

                    RetargetEnemyIntents(enemy, intents, i, target.Id);
                    intent = intents[i];
                }
            }

            bool success = await ExecuteEnemyAction(intent, source, target, ctk);

            if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn || enemy == null)
            {
                return false;
            }

            SyncEnemyState(enemy);

            foreach (var player in playerParty)
            {
                player.Member.CurrentHp = player.Unit.CurrentHP;
            }

            RefreshCharacterHp();

            if (CheckBattleEnd())
            {
                return false;
            }

            if (!success)
            {
                Debug.LogError($"적 행동 실행 실패 ({enemy.name}, {i + 1}번째, {intent.type})");
                return false;
            }
        }

        if (!enemy.CompleteAction(intents[0].actionId))
        {
            Debug.LogError($"적 행동 완료 처리 실패 ({enemy.name})");
            return false;
        }

        enemy.ClearIntent();
        return true;
    }

    private void RetargetEnemyIntents(EnemyController enemy, List<EnemyIntent> intents, int startIndex, int targetId)
    {
        for (int i = startIndex; i < intents.Count; i++)
        {
            EnemyIntent intent = intents[i];

            if (TargetsPlayer(intent) && intent.targetType == intents[startIndex].targetType)
            {
                intent.targetId = targetId;
                intents[i] = intent;
            }
        }

        enemy.ShowIntents(intents.GetRange(startIndex, intents.Count - startIndex));
    }

    private async UniTask<bool> ExecuteEnemyAction(EnemyIntent intent, BattleUnit source, BattleUnit target, CancellationToken ctk)
    {
        if (!TargetsPlayer(intent) || intent.targetType != EnemyTargetType.All)
        {
            return await EnemyActionExecutor.Execute(intent, source, target, ctk);
        }

        foreach (var player in playerParty)
        {
            if (ctk.IsCancellationRequested || State != BattleState.EnemyTurn)
            {
                return false;
            }

            if (player.Unit.IsDead)
            {
                continue;
            }

            intent.targetId = player.Unit.Id;

            if (!await EnemyActionExecutor.Execute(intent, source, player.Unit, ctk))
            {
                return false;
            }
        }

        return true;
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
            string status = unit.IsDead ? "Dead" : $"HP {unit.CurrentHP}/{unit.MaxHP}  Block {unit.Block}";

            GUI.Label(new Rect(35, 70 + i * 40, 470, 35), $"ID {unit.Id}  {playerParty[i].Member.Data.characterName}  {status}", style);
        }
    }
#endif
}