using System;
using System.Collections.Generic;
using UnityEngine;
using OZGL.Progression;

public class BattleController : MonoBehaviour
{
    [SerializeField] private BattleEntryPoint battleEntryPoint;
    [SerializeField] private CharacterData characterData;
    [SerializeField] private EnemyController enemyController;
    [SerializeField] private DiceManager diceManager;
    [SerializeField] private DiceTrayUI diceTrayUI;

    private readonly List<(BattleUnit Unit, PartyMember Member)> playerParty = new();
    private readonly List<EnemyController> enemies = new();
    private readonly List<(EnemyController Enemy, EnemyIntent Intent)> enemyIntents = new();

    private int turnNumber;
    private bool isResolvingSkill;

    public BattleState State { get; private set; } = BattleState.None;

    public event Action<BattleResult> BattleEnded;

    private void Start()
    {
        if (battleEntryPoint != null)
        {
            Initialize(battleEntryPoint.Setup);
        }
    }

    public void Initialize(BattleSetup setup)
    {
        if (State != BattleState.None)
        {
            return;
        }

        if (setup == null || characterData == null || enemyController == null || diceManager == null || diceTrayUI == null)
        {
            Debug.LogError("전투 초기화 데이터가 연결되지 않았습니다.");
            return;
        }

        if (characterData.maxHp <= 0 || characterData.startingSkills == null)
        {
            Debug.LogError("유효하지 않은 캐릭터 데이터");
            return;
        }

        if (setup.Player.StartingHealth <= 0 || setup.Player.StartingHealth > characterData.maxHp)
        {
            Debug.LogError("유효하지 않은 아군 시작 HP");
            return;
        }

        if (enemyController.NowHp <= 0f)
        {
            Debug.LogError("유효하지 않은 적 전투 데이터");
            return;
        }

        if (!Mathf.Approximately(enemyController.NowHp, setup.Enemy.StartingHealth))
        {
            Debug.LogError("BattleSetup과 몬스터의 시작 HP가 일치하지 않습니다.");
            return;
        }

        BattleUnit player = new BattleUnit(0, characterData.maxHp);
        PartyMember member = new PartyMember(characterData, 0);

        player.TakeDamage(characterData.maxHp - setup.Player.StartingHealth);

        member.CurrentHp = player.CurrentHP;

        InitializeBattle(new[] { (player, member) }, new[] { enemyController });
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
        HashSet<EnemyController> enemyReferences = new();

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

        foreach (EnemyController enemy in enemyControllers)
        {
            if (enemy == null || enemy.NowHp <= 0f || !enemyReferences.Add(enemy))
            {
                Debug.LogError("유효하지 않거나 중복된 적 전투 데이터");
                return;
            }
        }

        State = BattleState.Initializing;

        playerParty.Clear();
        playerParty.AddRange(players);

        enemies.Clear();
        enemies.AddRange(enemyControllers);

        enemyIntents.Clear();

        turnNumber = 0;
        isResolvingSkill = false;

        diceTrayUI.SetTryUseSkillHandler(TryUseSkill);

        diceManager.ClearDice();

        StartPlayerTurn();
    }

    private void StartPlayerTurn()
    {
        turnNumber++;

        if (!PrepareEnemyIntents())
        {
            Debug.LogError("적 행동 예고 초기화 실패");
            return;
        }

        foreach (var player in playerParty)
        {
            if (player.Unit.IsDead)
            {
                continue;
            }

            player.Unit.ResetBlock();

            // 아군 버프 및 디버프 갱신

            player.Member.ResetAllSlots();
        }

        diceManager.RollDice(3);

        State = BattleState.PlayerTurn;
    }

    private bool PrepareEnemyIntents()
    {
        enemyIntents.Clear();

        BattleUnit target = GetOnlyLivingPlayer();

        if (target == null)
        {
            Debug.LogError("현재 MVP에서는 생존 아군 1명을 대상으로 적 행동을 결정합니다.");
            return false;
        }

        foreach (EnemyController enemy in enemies)
        {
            if (enemy.NowHp <= 0f)
            {
                continue;
            }

            EnemyIntent intent = enemy.GetIntent(turnNumber, target.Id);

            if (!IsValidEnemyIntent(intent, target.Id))
            {
                Debug.LogError("유효하지 않은 적 행동 정보 또는 초기화되지 않은 행동 패턴");
                return false;
            }

            enemyIntents.Add((enemy, intent));
        }

        foreach (var entry in enemyIntents)
        {
            entry.Enemy.ShowIntent(entry.Intent);
        }

        return true;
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
                return true;

            default:
                return false;
        }
    }

    private BattleUnit GetOnlyLivingPlayer()
    {
        BattleUnit target = null;

        foreach (var player in playerParty)
        {
            if (player.Unit.IsDead)
            {
                continue;
            }

            if (target != null)
            {
                return null;
            }

            target = player.Unit;
        }

        return target;
    }

    private EnemyController GetOnlyLivingEnemy()
    {
        EnemyController target = null;

        foreach (EnemyController enemy in enemies)
        {
            if (enemy.NowHp <= 0f)
            {
                continue;
            }

            if (target != null)
            {
                return null;
            }

            target = enemy;
        }

        return target;
    }

    public bool TryUseSkill(int dieId, int slotId)
    {
        if (State != BattleState.PlayerTurn || isResolvingSkill)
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
            EnemyController attackTarget = GetOnlyLivingEnemy();

            if (!TryUseSkillWithFace(dice.GetFace(), slotId, attackTarget))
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

    private bool TryUseSkillWithFace(int face, int slotId, EnemyController attackTarget = null)
    {
        if (State != BattleState.PlayerTurn || face < 1 || face > 6)
        {
            return false;
        }

        foreach (var player in playerParty)
        {
            if (player.Unit.IsDead)
            {
                continue;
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

                if (!ApplySkillEffect(effect, player.Unit, attackTarget))
                {
                    return false;
                }

                slot.MarkUsed();

                return true;
            }
        }

        return false;
    }

    private bool ApplySkillEffect(SkillEffect effect, BattleUnit caster, EnemyController attackTarget)
    {
        if (effect == null || effect.value <= 0 || caster == null || caster.IsDead)
        {
            return false;
        }

        switch (effect.type)
        {
            case SkillEffectType.Attack:
                if (attackTarget == null || attackTarget.NowHp <= 0f || !enemies.Contains(attackTarget))
                {
                    return false;
                }

                attackTarget.TakeDamage(effect.value);
                return true;

            case SkillEffectType.Defense:
                caster.AddBlock(effect.value);
                return true;

            default:
                return false;
        }
    }

    public void EndPlayerTurn()
    {
        if (State != BattleState.PlayerTurn || isResolvingSkill)
        {
            return;
        }

        diceManager.ClearDice();

        if (CheckBattleEnd())
        {
            return;
        }

        StartEnemyTurn();
    }

    private void StartEnemyTurn()
    {
        State = BattleState.EnemyTurn;

        // 살아 있는 각 적의 버프 및 디버프 갱신

        foreach (var entry in enemyIntents)
        {
            if (entry.Enemy.NowHp <= 0f)
            {
                continue;
            }

            if (!ExecuteEnemyAction(entry.Enemy, entry.Intent))
            {
                Debug.LogError("적 행동 실행 실패");
                return;
            }

            if (CheckBattleEnd())
            {
                return;
            }
        }

        EndEnemyTurn();
    }

    private bool ExecuteEnemyAction(EnemyController enemy, EnemyIntent intent)
    {
        if (State != BattleState.EnemyTurn || enemy == null || enemy.NowHp <= 0f || !enemies.Contains(enemy))
        {
            return false;
        }

        IDamageReceiver receiver = null;

        if (intent.type == EnemyActionType.Attack)
        {
            foreach (var player in playerParty)
            {
                if (player.Unit.Id != intent.targetId || player.Unit.IsDead)
                {
                    continue;
                }

                receiver = new PlayerDamageReceiver(player.Unit);
                break;
            }

            if (receiver == null)
            {
                return false;
            }
        }

        bool success = enemy.ExecuteNextAction(intent, receiver);

        foreach (var player in playerParty)
        {
            player.Member.CurrentHp = player.Unit.CurrentHP;
        }

        return success;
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

        if (enemies.TrueForAll(enemy => enemy.NowHp <= 0f))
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

        enemyIntents.Clear();

        diceManager.ClearDice();

        BattleEnded?.Invoke(result);

        if (battleEntryPoint != null)
        {
            OZGL.Progression.BattleResult progressionResult = result == BattleResult.Victory ? OZGL.Progression.BattleResult.Victory : OZGL.Progression.BattleResult.Defeat;

            battleEntryPoint.ReportResult(progressionResult);
        }
    }

    private sealed class PlayerDamageReceiver : IDamageReceiver
    {
        private readonly BattleUnit unit;

        public PlayerDamageReceiver(BattleUnit unit)
        {
            this.unit = unit;
        }

        public void TakeDamage(float damage)
        {
            if (damage <= 0f || float.IsNaN(damage) || float.IsInfinity(damage))
            {
                return;
            }

            unit.TakeDamage(Mathf.RoundToInt(damage));
        }
    }
}