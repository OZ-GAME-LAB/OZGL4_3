using System.Collections.Generic;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace EnemyTesting
{
    [AddComponentMenu("Enemy/Test/Enemy Pattern Test")]
    public class EnemyPatternTest : MonoBehaviour
    {
        [SerializeField, Min(1)] private int targetMaxHp = 100;
        [SerializeField] private int targetId;
        [SerializeField] private TestPlayerController player;
        [SerializeField] private TMP_FontAsset healthFont;
        [SerializeField] private List<EnemyController> enemies = new();

        private class EnemyEntry
        {
            public EnemyController controller;
            public GameObject resetTemplate;
            public string displayName;
            public BattleUnit unit;
            public EnemyUnitState initialState;
            public EnemyUnitState state;
            public readonly List<EnemyIntent> intents = new(4);
            public bool hasIntent;
        }

        private readonly List<EnemyEntry> enemyEntries = new();
        private readonly StringBuilder actionSummary = new(256);
        private BattleUnit playerUnit;
        private GameObject playerTemplate;
        private bool initialized;
        private bool battleEnded;
        private CancellationTokenSource turnCancellation;
        private int turnNumber;
        private string lastAction;
        private string battleMessage;
        private bool resetting;
        private Vector2 scrollPosition;

        private void Start()
        {
            if (player == null || player.gameObject == gameObject)
            {
                Debug.LogWarning("별도 오브젝트의 TestPlayerController를 연결하세요.", this);
                return;
            }

            if (!InitializeEnemies())
                return;

            // 플레이어가 삭제된 후에도 초기화할 수 있도록 원본을 보관합니다.
            playerTemplate = CreateResetTemplate(player.gameObject, "Player Reset Template");

            initialized = true;
            ResetPattern();
        }

        private bool InitializeEnemies()
        {
            enemyEntries.Clear();
            if (enemies.Count == 0)
            {
                Debug.LogWarning("테스트할 적을 Enemies에 등록하세요.", this);
                return false;
            }

            int nextId = 0;
            foreach (EnemyController enemy in enemies)
            {
                if (enemy == null || enemyEntries.Exists(entry => entry.controller == enemy))
                {
                    Debug.LogWarning("적 목록의 누락 또는 중복 등록을 확인하세요.", this);
                    return false;
                }

                EnemyUnitState state = enemy.GetUnitData();
                if (state.maxHp <= 0 || state.nowHp <= 0)
                {
                    Debug.LogWarning($"{enemy.name}의 초기 스탯을 확인하세요.", this);
                    return false;
                }

                if (nextId == targetId)
                    nextId++;

                GameObject resetTemplate = CreateResetTemplate(
                    enemy.gameObject, enemy.name + " Reset Template");

                enemyEntries.Add(new EnemyEntry
                {
                    controller = enemy,
                    resetTemplate = resetTemplate,
                    displayName = enemy.name,
                    unit = new BattleUnit(nextId, state.maxHp),
                    initialState = state
                });
                enemy.OnIntentRefreshRequested += HandleIntentRefresh;
                nextId++;
            }

            return true;
        }

        private GameObject CreateResetTemplate(GameObject source, string templateName)
        {
            GameObject template = Instantiate(source, transform);
            template.name = templateName;
            template.SetActive(false);

            return template;
        }

        public void ResetPattern()
        {
            if (!initialized)
                return;

            CancelTurn();
            resetting = true;

            if (player == null)
            {
                GameObject restoredPlayer = Instantiate(playerTemplate);
                restoredPlayer.name = "Test Player";
                restoredPlayer.SetActive(true);
                player = restoredPlayer.GetComponent<TestPlayerController>();
            }

            playerUnit = new BattleUnit(targetId, Mathf.Max(1, targetMaxHp));
            player.Initialize(targetId, playerUnit.MaxHP, healthFont);

            foreach (EnemyEntry entry in enemyEntries)
            {
                if (entry.controller == null)
                {
                    GameObject restoredEnemy = Instantiate(entry.resetTemplate);
                    restoredEnemy.name = entry.displayName;
                    restoredEnemy.SetActive(true);
                    entry.controller = restoredEnemy.GetComponent<EnemyController>();
                    entry.controller.OnIntentRefreshRequested += HandleIntentRefresh;
                }

                entry.state = entry.initialState;
                entry.unit = new BattleUnit(entry.unit.Id, entry.state.maxHp,
                    entry.state.nowHp, entry.state.block, entry.state.attackBonus,
                    entry.state.damageTakenMultiplier);
                entry.controller.ApplyUnitState(entry.state);
                entry.controller.ResetPattern();
            }

            battleEnded = false;
            turnNumber = 1;
            battleMessage = "";
            lastAction = "아직 실행한 행동 없음";
            resetting = false;

            foreach (EnemyEntry entry in enemyEntries)
                entry.controller.RefreshPhase();

            UpdateIntents();
        }

        public void DamageEnemy(int enemyId, int damage)
        {
            if (!initialized || battleEnded || turnCancellation != null || damage <= 0)
                return;

            EnemyEntry entry = enemyEntries.Find(entry => entry.unit.Id == enemyId);
            if (entry == null || entry.unit.IsDead)
                return;

            entry.unit.TakeDamage(damage);
            SyncEnemyState(entry);

            if (!entry.unit.IsDead)
            {
                entry.controller.RefreshPhase();
                return;
            }

            entry.hasIntent = false;
            entry.intents.Clear();
            entry.controller?.ClearIntent();
            if (enemyEntries.TrueForAll(enemy => enemy.unit.IsDead))
                StopBattle("승리");
        }

        public void StunEnemy(int enemyId)
        {
            if (!initialized || battleEnded || turnCancellation != null)
                return;

            EnemyEntry entry = enemyEntries.Find(entry => entry.unit.Id == enemyId);

            if (entry == null || entry.unit.IsDead || entry.controller == null)
                return;

            entry.controller.ApplyStun();
        }

        public void EndPlayerTurn()
        {
            if (!initialized || battleEnded || player == null ||
                !isActiveAndEnabled || turnCancellation != null)
                return;

            ExecuteEnemyTurn().Forget();
        }

        private async UniTask ExecuteEnemyTurn()
        {
            var cancellation = new CancellationTokenSource();
            turnCancellation = cancellation;
            CancellationToken ctk = cancellation.Token;

            try
            {
                // 실행 전에 모든 적의 예고를 검증합니다.
                foreach (EnemyEntry entry in enemyEntries)
                {
                    if (entry.unit.IsDead)
                        continue;

                    if (!ValidateIntents(entry))
                    {
                        StopBattle($"적 {entry.unit.Id}의 행동 예고를 확인하세요.");
                        return;
                    }
                }

                actionSummary.Clear();
                foreach (EnemyEntry entry in enemyEntries)
                {
                    if (entry.unit.IsDead)
                        continue;

                    entry.unit.ResetBlock();
                    int actionId = entry.intents[0].actionId;

                    foreach (EnemyIntent intent in entry.intents)
                    {
                        if (ctk.IsCancellationRequested)
                            return;

                        bool needsTarget = intent.type == EnemyActionType.Attack
                            || intent.type == EnemyActionType.Debuff;
                        BattleUnit target = needsTarget ? playerUnit : null;
                        bool executed = await EnemyActionExecutor.Execute(
                            intent, entry.unit, target, ctk);

                        // 초기화 또는 비활성화 후에는 이전 턴의 결과를 반영하지 않습니다.
                        if (ctk.IsCancellationRequested)
                            return;

                        SyncEnemyState(entry);
                        player.ApplyBattleHealth(playerUnit.CurrentHP, playerUnit.MaxHP);
                        if (!executed)
                        {
                            StopBattle($"적 {entry.unit.Id}의 행동 처리에 실패했습니다.");
                            return;
                        }

                        if (actionSummary.Length > 0)
                            actionSummary.Append(" / ");
                        actionSummary.Append("적 ").Append(entry.unit.Id).Append(": ")
                            .Append(intent.type).Append(' ').Append(intent.value);

                        if (playerUnit.IsDead)
                        {
                            lastAction = actionSummary.ToString();
                            StopBattle("패배");
                            return;
                        }
                    }

                    if (!entry.controller.CompleteAction(actionId))
                    {
                        StopBattle($"적 {entry.unit.Id}의 행동 처리에 실패했습니다.");
                        return;
                    }

                    entry.hasIntent = false;
                    entry.intents.Clear();
                    entry.controller.RefreshPhase();
                    if (playerUnit.IsDead)
                        break;
                }

                lastAction = actionSummary.ToString();
                if (playerUnit.IsDead)
                {
                    StopBattle("패배");
                    return;
                }

                turnNumber++;
                UpdateIntents();
            }
            finally
            {
                if (turnCancellation == cancellation)
                    turnCancellation = null;

                cancellation.Dispose();
            }
        }

        private void CancelTurn()
        {
            CancellationTokenSource cancellation = turnCancellation;
            turnCancellation = null;
            cancellation?.Cancel();
        }

        private void OnDisable()
        {
            if (turnCancellation != null)
                StopBattle("행동이 중단되었습니다. 초기화하세요.");

            CancelTurn();
        }

        private void OnDestroy()
        {
            foreach (EnemyEntry entry in enemyEntries)
            {
                if (entry.controller != null)
                    entry.controller.OnIntentRefreshRequested -= HandleIntentRefresh;
            }
        }

        private void HandleIntentRefresh(EnemyController enemy)
        {
            if (!initialized || resetting || battleEnded || turnCancellation != null)
                return;

            EnemyEntry entry = enemyEntries.Find(entry => entry.controller == enemy);
            if (entry != null)
                UpdateIntent(entry);
        }

        private void UpdateIntents()
        {
            foreach (EnemyEntry entry in enemyEntries)
            {
                UpdateIntent(entry);
                if (battleEnded)
                    return;
            }
        }

        private void UpdateIntent(EnemyEntry entry)
        {
            entry.hasIntent = false;
            entry.intents.Clear();
            if (entry.unit.IsDead || entry.controller == null)
            {
                entry.controller?.ClearIntent();
                return;
            }

            entry.hasIntent = entry.controller.TryGetIntents(
                entry.controller.TurnNumber, entry.intents);
            if (!entry.hasIntent)
            {
                entry.controller.ClearIntent();
                StopBattle($"적 {entry.unit.Id}의 패턴 데이터를 확인하세요.");
                return;
            }

            // 이 독립 테스트는 플레이어가 한 명이므로 전방·후방·전체 대상이 같습니다.
            for (int i = 0; i < entry.intents.Count; i++)
            {
                EnemyIntent intent = entry.intents[i];
                if (intent.type == EnemyActionType.Attack || intent.type == EnemyActionType.Debuff)
                {
                    intent.targetId = playerUnit.Id;
                    entry.intents[i] = intent;
                }
            }

            if (!ValidateIntents(entry))
            {
                StopBattle($"적 {entry.unit.Id}의 행동 예고를 확인하세요.");
                return;
            }

            entry.controller.ShowIntents(entry.intents);
        }

        private bool ValidateIntents(EnemyEntry entry)
        {
            if (!entry.hasIntent || entry.intents.Count == 0)
                return false;

            int actionId = entry.intents[0].actionId;
            foreach (EnemyIntent intent in entry.intents)
            {
                if (intent.actionId != actionId || intent.value < 0f
                    || float.IsNaN(intent.value) || float.IsInfinity(intent.value))
                    return false;

                switch (intent.type)
                {
                    case EnemyActionType.Attack:
                        if (intent.targetId != playerUnit.Id || intent.count < 1)
                            return false;
                        break;
                    case EnemyActionType.Debuff:
                        if (intent.targetId != playerUnit.Id || intent.count < 1
                            || intent.value < 1f || intent.value != (int)intent.value
                            || intent.debuffType == DebuffType.None)
                            return false;
                        break;
                    case EnemyActionType.Defend:
                    case EnemyActionType.Buff:
                    case EnemyActionType.Stunned:
                        break;
                    default:
                        return false;
                }
            }

            return true;
        }

        private void SyncEnemyState(EnemyEntry entry)
        {
            entry.state.maxHp = entry.unit.MaxHP;
            entry.state.nowHp = entry.unit.CurrentHP;
            entry.state.block = entry.unit.Block;
            entry.state.attackBonus = entry.unit.AttackBonus;
            entry.state.damageTakenMultiplier = entry.unit.DamageTakenMultiplier;
            entry.controller.ApplyUnitState(entry.state);
        }

        private void StopBattle(string message)
        {
            battleEnded = true;
            battleMessage = message;
            foreach (EnemyEntry entry in enemyEntries)
            {
                entry.hasIntent = false;
                entry.intents.Clear();
                entry.controller?.ClearIntent();
            }
        }

        private void OnGUI()
        {
            if (!initialized)
                return;

            Font previousFont = GUI.skin.font;
            if (healthFont != null && healthFont.sourceFontFile != null)
                GUI.skin.font = healthFont.sourceFontFile;

            GUILayout.BeginArea(new Rect(16, 16, 460, Mathf.Max(100, Screen.height - 32)), GUI.skin.box);
            scrollPosition = GUILayout.BeginScrollView(scrollPosition);
            GUILayout.Label("기절 / 조건부 패턴 테스트");
            GUILayout.Label("피해 5를 두 번 적용하면 HP 50% 조건에 도달합니다.");
            GUILayout.Label($"플레이어 {turnNumber}턴");
            GUILayout.Label($"플레이어 체력: {playerUnit.CurrentHP} / {playerUnit.MaxHP}");
            GUILayout.Label($"직전 행동: {lastAction}");
            GUILayout.Label(battleMessage);

            GUI.enabled = !battleEnded && turnCancellation == null;
            if (GUILayout.Button("플레이어 턴 종료"))
                EndPlayerTurn();

            foreach (EnemyEntry entry in enemyEntries)
            {
                GUILayout.Space(8);
                GUILayout.Label($"적 {entry.unit.Id} ({entry.displayName}) " +
                    $"체력 {entry.unit.CurrentHP} / {entry.unit.MaxHP} ({entry.unit.Block})");
                if (entry.hasIntent)
                {
                    foreach (EnemyIntent intent in entry.intents)
                        GUILayout.Label($"예고: {intent.type}, 수치 {intent.value}, 횟수 {intent.count}");
                }
                else
                {
                    GUILayout.Label("행동 예고 없음");
                }

                GUI.enabled = !battleEnded && turnCancellation == null && !entry.unit.IsDead;
                if (GUILayout.Button($"적 {entry.unit.Id}에게 피해 5"))
                    DamageEnemy(entry.unit.Id, 5);

                if (GUILayout.Button($"적 {entry.unit.Id}에게 기절 1턴"))
                    StunEnemy(entry.unit.Id);
            }

            GUI.enabled = true;
            if (GUILayout.Button("초기화"))
                ResetPattern();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.skin.font = previousFont;
        }
    }
}
