using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Cysharp.Threading.Tasks;
using OZGL.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EnemyTesting
{
    // 이 씬에서만 전투의 기존 내부 진입점을 연결하는 테스트 어댑터다.
    [DefaultExecutionOrder(-1000)]
    public class TrioInheritanceSceneTest : MonoBehaviour
    {
        private const string TestScenePath = "Assets/00.Scenes/Enemy Test Scene/EnemyTestScene.unity";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [SerializeField] private BattleController battleController;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private EnemyEncounterData encounter;
        [SerializeField] private BattleSetup playerSetup;
        [SerializeField] private GameObject singleEnemyGroup;
        [SerializeField] private GameObject trioControls;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button singleModeButton;
        [SerializeField] private Button trioModeButton;
        [SerializeField] private Button[] defeatButtons;
        [SerializeField] private Button keepGuardButton;

        private static bool requestedTrioMode;
        private bool trioMode;
        private bool initialized;
        private bool reloading;
        private readonly List<EnemyController> spawnResults = new(3);
        private readonly Elite_Trio[] members = new Elite_Trio[3];
        private readonly BattleUnit[] units = new BattleUnit[3];
        private readonly object[] createPlayerArgs = new object[2];
        private readonly object[] initializeArgs = new object[2];
        private readonly object[] damageArgs = new object[2];
        private readonly StringBuilder statusBuilder = new(256);
        private MethodInfo createPlayers;
        private MethodInfo initializeBattle;
        private MethodInfo applyDamage;
        private MethodInfo checkBattleEnd;
        private FieldInfo enemyUnits;
        private FieldInfo memberId;

        public bool IsTrioMode => trioMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMode() => requestedTrioMode = false;

        private void Awake()
        {
            if (gameObject.scene.path != TestScenePath || battleController == null ||
                trioControls == null || singleModeButton == null || trioModeButton == null ||
                singleEnemyGroup == null || keepGuardButton == null)
            {
                enabled = false;
                return;
            }

            trioMode = requestedTrioMode;
            trioControls.SetActive(trioMode);
            singleModeButton.interactable = trioMode;
            trioModeButton.interactable = !trioMode;

            if (!trioMode)
                return;

            // 단일 전투 Start와의 중복 초기화를 막는다. 실행 중 인스턴스만 변경한다.
            battleController.enabled = false;
            singleEnemyGroup.SetActive(false);
            typeof(BattleController).GetField("battleEntryPoint", PrivateInstance)
                ?.SetValue(battleController, null);
        }

        private void Start()
        {
            if (trioMode)
                InitializeTrio();

            RefreshDisplayLoop().Forget();
        }

        private void InitializeTrio()
        {
            createPlayers = typeof(BattleController).GetMethod("TryCreatePlayers", PrivateInstance);
            initializeBattle = typeof(BattleController).GetMethod("InitializeBattle", PrivateInstance);
            applyDamage = typeof(BattleController).GetMethod("ApplyDamageToEnemy", PrivateInstance);
            checkBattleEnd = typeof(BattleController).GetMethod("CheckBattleEnd", PrivateInstance);
            enemyUnits = typeof(BattleController).GetField("enemyUnits", PrivateInstance);
            memberId = typeof(Elite_Trio).GetField("memberId", PrivateInstance);

            if (createPlayers == null || initializeBattle == null || applyDamage == null ||
                checkBattleEnd == null || enemyUnits == null || memberId == null ||
                spawner == null || encounter == null || playerSetup == null)
            {
                Fail("트리오 테스트의 참조와 기존 전투 함수를 확인하세요.");
                return;
            }

            createPlayerArgs[0] = playerSetup;
            createPlayerArgs[1] = null;
            if (!(bool)createPlayers.Invoke(battleController, createPlayerArgs) ||
                !spawner.TrySpawn(encounter, spawnResults) || spawnResults.Count != 3)
            {
                Fail("트리오 테스트 초기화 실패: 플레이어와 스폰 위치를 확인하세요.");
                return;
            }

            initializeArgs[0] = createPlayerArgs[1];
            initializeArgs[1] = spawnResults;
            initializeBattle.Invoke(battleController, initializeArgs);
            var registered = enemyUnits.GetValue(battleController)
                as Dictionary<EnemyController, BattleUnit>;

            foreach (EnemyController enemy in spawnResults)
            {
                if (enemy is not Elite_Trio trio || registered == null ||
                    !registered.TryGetValue(enemy, out BattleUnit unit))
                {
                    Fail("트리오 멤버 등록 실패.");
                    return;
                }

                int index = (int)(TrioId)memberId.GetValue(trio);
                if (index < 0 || index >= members.Length || members[index] != null)
                {
                    Fail("트리오 멤버 ID 중복 또는 누락.");
                    return;
                }

                members[index] = trio;
                units[index] = unit;
                CenterRuntimeVisuals(trio);
            }

            initialized = battleController.State == BattleState.PlayerTurn;
            if (!initialized)
                Fail("트리오 전투가 플레이어 턴으로 시작하지 못했습니다.");
        }

        private static void CenterRuntimeVisuals(EnemyController enemy)
        {
            // 프리팹 원본이나 스폰포인트를 바꾸지 않고 인스턴스의 잔여 오프셋만 보정한다.
            var sprite = enemy.GetComponentInChildren<SpriteRenderer>();
            if (sprite == null)
                return;

            Vector3 offset = enemy.transform.InverseTransformPoint(sprite.bounds.center);
            foreach (Transform child in enemy.transform)
                child.localPosition -= offset;

            // 가로 스폰 간격은 유지하고, 긴 체력·복합 예고가 겹치지 않게 표시만 줄인다.
            foreach (TMP_Text text in enemy.GetComponentsInChildren<TMP_Text>(true))
                text.fontSize *= 0.78f;
        }

        public void StartSingleTest() => Reload(false);
        public void StartTrioTest() => Reload(true);
        public void RestartTest() => Reload(trioMode);

        private void Reload(bool useTrio)
        {
            if (reloading || gameObject.scene.path != TestScenePath)
                return;

            reloading = true;
            requestedTrioMode = useTrio;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                TestScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(TestScenePath);
#endif
        }

        public void DefeatGuard() => DefeatMember(TrioId.Guard);
        public void DefeatRaider() => DefeatMember(TrioId.Raider);
        public void DefeatBerserker() => DefeatMember(TrioId.Berserker);

        public void KeepGuardOnly()
        {
            DefeatMember(TrioId.Raider);
            DefeatMember(TrioId.Berserker);
        }

        private void DefeatMember(TrioId id)
        {
            int index = (int)id;
            if (!CanDefeat(index))
                return;

            BattleUnit unit = units[index];
            float multiplier = unit.DamageTakenMultiplier;
            if (multiplier <= 0f)
                return;

            int damage = Mathf.CeilToInt((unit.CurrentHP + unit.Block) / multiplier);
            damageArgs[0] = members[index];
            damageArgs[1] = damage;

            // 실제 피해 적용·상태 동기화·사망 이벤트를 통과한다.
            if ((bool)applyDamage.Invoke(battleController, damageArgs))
                checkBattleEnd.Invoke(battleController, null);

            RefreshDisplay();
        }

        private bool CanDefeat(int index)
        {
            return initialized && !reloading && battleController.State == BattleState.PlayerTurn &&
                members[index] != null && units[index] != null && !units[index].IsDead;
        }

        private async UniTaskVoid RefreshDisplayLoop()
        {
            while (this != null && !destroyCancellationToken.IsCancellationRequested)
            {
                RefreshDisplay();
                bool canceled = await UniTask.Delay(100, cancellationToken: destroyCancellationToken)
                    .SuppressCancellationThrow();
                if (canceled)
                    return;
            }
        }

        private void RefreshDisplay()
        {
            for (int i = 0; i < defeatButtons.Length; i++)
                defeatButtons[i].interactable = CanDefeat(i);
            keepGuardButton.interactable = CanDefeat((int)TrioId.Guard) &&
                (CanDefeat((int)TrioId.Raider) || CanDefeat((int)TrioId.Berserker));

            if (status == null || battleController == null)
                return;

            if (!trioMode)
            {
                status.SetText("단일 적 모드 · 기존 적 선택 / 주사위 / 스킬 / 턴 종료 사용");
                return;
            }

            if (!initialized)
                return;

            statusBuilder.Clear();
            statusBuilder.Append("트리오 모드 · ").Append(battleController.State);
            for (int i = 0; i < units.Length; i++)
            {
                statusBuilder.AppendLine();
                statusBuilder.Append(i == 0 ? "Guard" : i == 1 ? "Raider" : "Berserker").Append(": ");
                BattleUnit unit = units[i];
                if (unit == null || unit.IsDead)
                    statusBuilder.Append("사망");
                else
                    statusBuilder.Append("HP ").Append(unit.CurrentHP).Append('/').Append(unit.MaxHP)
                        .Append(" · 방어 ").Append(unit.Block).Append(" · 공격력 +").Append(unit.AttackBonus);
            }
            status.SetText(statusBuilder);
        }

        private void Fail(string message)
        {
            initialized = false;
            if (status != null)
                status.SetText(message);
            Debug.LogError(message, this);
        }

        private void OnDestroy()
        {
            if (trioMode && spawner != null)
                spawner.DespawnAll();
        }
    }
}
