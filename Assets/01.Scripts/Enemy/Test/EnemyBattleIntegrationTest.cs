using System.Collections.Generic;
using System.Reflection;
using OZGL.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EnemyTesting
{
    public class EnemyBattleIntegrationTest : MonoBehaviour
    {
        [SerializeField] private BattleController battleController;
        [SerializeField] private BattleSetup setup;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private EnemyEncounterData encounter;
        [SerializeField] private CombatHealthView playerHealth;
        [SerializeField] private TMP_FontAsset healthFont;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private DiceTrayUI diceTray;

        private EnemyController enemy;
        private List<(BattleUnit Unit, PartyMember Member)> playerParty;
        private string resultText = "";
        private Dictionary<EnemyController, BattleUnit> enemyUnits;
        private List<(EnemyController Enemy, EnemyIntent Intent)> enemyIntents;
        private MethodInfo checkBattleEnd;
        private bool initialized;

        private readonly List<EnemyController> spawnResults = new(5);

        private void Start()
        {
            if (battleController == null || setup == null || spawner == null || encounter == null ||
                playerHealth == null || statusText == null || diceTray == null)
            {
                Debug.LogError("적 전투 연동 테스트의 참조를 확인하세요.", this);
                enabled = false;
                return;
            }

            if (encounter.enemySpawnDatas == null || encounter.enemySpawnDatas.Count != 1 ||
                battleController.State != BattleState.None)
            {
                statusText.text = "전투 시작 전 상태와 적 한 마리 구성을 확인하세요.";
                enabled = false;
                return;
            }

            // 전투 코드에 조회 API가 없어 테스트 표시용으로만 상태를 읽습니다.
            FieldInfo partyField = typeof(BattleController).GetField(
                "playerParty", BindingFlags.Instance | BindingFlags.NonPublic);
            // 생성된 적의 공개 등록 API가 생기면 이 테스트용 주입을 교체합니다.
            FieldInfo enemyField = typeof(BattleController).GetField(
                "enemyController", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo unitsField = typeof(BattleController).GetField(
                "enemyUnits", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo intentsField = typeof(BattleController).GetField(
                "enemyIntents", BindingFlags.Instance | BindingFlags.NonPublic);
            checkBattleEnd = typeof(BattleController).GetMethod(
                "CheckBattleEnd", BindingFlags.Instance | BindingFlags.NonPublic);
            if (partyField == null || enemyField == null || unitsField == null ||
                intentsField == null || checkBattleEnd == null)
            {
                Debug.LogError("전투의 적 등록 및 상태 조회 경로를 확인하세요.", this);
                enabled = false;
                return;
            }

            if (!spawner.TrySpawn(encounter, spawnResults))
            {
                statusText.text = "적 스폰 실패. 프리팹과 스폰 위치를 확인하세요.";
                enabled = false;
                return;
            }

            enemy = spawnResults[0];
            enemyField.SetValue(battleController, enemy);
            battleController.BattleEnded += ShowResult;
            playerHealth.Initialize(healthFont);
            battleController.Initialize(setup);
            playerParty = partyField.GetValue(battleController)
                as List<(BattleUnit Unit, PartyMember Member)>;
            enemyUnits = unitsField.GetValue(battleController)
                as Dictionary<EnemyController, BattleUnit>;
            enemyIntents = intentsField.GetValue(battleController)
                as List<(EnemyController Enemy, EnemyIntent Intent)>;

            if (playerParty == null || playerParty.Count != 1 || enemyUnits == null ||
                enemyIntents == null || !enemyUnits.ContainsKey(enemy) ||
                battleController.State != BattleState.PlayerTurn)
            {
                statusText.text = "전투 초기화 실패. Console과 연결된 데이터를 확인하세요.";
                spawner.DespawnAll();
                enabled = false;
                return;
            }

            enemy.OnIntentRefreshRequested += HandleIntentRefresh;
            diceTray.SetTryUseSkillHandler(TryUseSkill);
            initialized = true;
            enemy.RefreshPhase();
            RefreshIntent();
            UpdateDisplay();
        }

        // 기존 드롭 경로를 유지하고, 정식 전투 연동 전에는 테스트에서 예고를 갱신합니다.
        public bool TryUseSkill(int dieId, int slotId)
        {
            if (!initialized || battleController.State != BattleState.PlayerTurn)
                return false;

            bool success = battleController.TryUseSkill(dieId, slotId);
            if (success && battleController.State == BattleState.PlayerTurn && enemy != null)
            {
                enemy.RefreshPhase();
                RefreshIntent();
            }

            return success;
        }

        private void HandleIntentRefresh(EnemyController changedEnemy)
        {
            if (changedEnemy == enemy)
                RefreshIntent();
        }

        private void RefreshIntent()
        {
            if (!initialized || battleController.State != BattleState.PlayerTurn ||
                enemy == null || enemyUnits[enemy].IsDead)
                return;

            // 적 한 마리 테스트이므로 조회 실패 시 이전 공격 예고를 남기지 않습니다.
            enemyIntents.Clear();
            if (!enemy.TryGetIntent(enemy.TurnNumber, playerParty[0].Unit.Id,
                out EnemyIntent intent))
            {
                enemy.ClearIntent();
                resultText = "행동 예고 갱신에 실패했습니다. 테스트를 초기화하세요.";
                statusText.text = resultText;
                initialized = false;
                return;
            }

            enemyIntents.Add((enemy, intent));
            enemy.ShowIntent(intent);
        }

        public void StunEnemy()
        {
            if (!initialized || battleController.State != BattleState.PlayerTurn || enemy == null)
                return;

            enemy.ApplyStun();
        }

        public void DamageEnemy()
        {
            if (!initialized || battleController.State != BattleState.PlayerTurn || enemy == null)
                return;

            BattleUnit unit = enemyUnits[enemy];
            if (unit.IsDead)
                return;

            unit.TakeDamage(5);
            EnemyUnitState state = enemy.GetUnitData();
            state.maxHp = unit.MaxHP;
            state.nowHp = unit.CurrentHP;
            state.block = unit.Block;
            state.attackBonus = unit.AttackBonus;
            state.damageTakenMultiplier = unit.DamageTakenMultiplier;
            enemy.ApplyUnitState(state);

            bool ended = (bool)checkBattleEnd.Invoke(battleController, null);
            if (!ended && enemy != null)
            {
                enemy.RefreshPhase();
                RefreshIntent();
            }
        }

        public void RestartTest()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                gameObject.scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(gameObject.scene.path);
#endif
        }

        public void EndPlayerTurn()
        {
            if (!initialized || battleController.State != BattleState.PlayerTurn)
                return;

            RefreshIntent();
            if (initialized)
                battleController.EndPlayerTurn();
        }

        private void LateUpdate()
        {
            if (initialized && playerParty != null && playerParty.Count == 1)
                UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            BattleUnit player = playerParty[0].Unit;
            playerHealth.ShowHealth(player.CurrentHP, player.MaxHP, player.Block);
            playerHealth.gameObject.SetActive(!player.IsDead);
            statusText.text = $"상태: {battleController.State} {resultText}\n" +
                $"플레이어 {player.CurrentHP}/{player.MaxHP} ({player.Block}) / " +
                GetEnemyStatus();
        }

        private string GetEnemyStatus()
        {
            if (enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit unit))
                return "적 사망";

            return $"적 {unit.CurrentHP}/{unit.MaxHP} ({unit.Block})";
        }

        private void OnGUI()
        {
            if (!initialized)
                return;

            Font previousFont = GUI.skin.font;
            if (healthFont != null && healthFont.sourceFontFile != null)
                GUI.skin.font = healthFont.sourceFontFile;

            GUILayout.BeginArea(new Rect(16, 110, 350, 210), GUI.skin.box);
            GUILayout.Label("주사위를 공격 / 방어 슬롯으로 드래그하세요.");
            GUILayout.Label("적 HP 50% 이하: 기절 후 강화 패턴");
            GUI.enabled = battleController.State == BattleState.PlayerTurn && enemy != null;
            if (GUILayout.Button("적에게 피해 5 (테스트)"))
                DamageEnemy();
            if (GUILayout.Button("적에게 기절 (테스트)"))
                StunEnemy();
            GUI.enabled = true;
            if (GUILayout.Button("테스트 처음부터"))
                RestartTest();
            GUILayout.EndArea();
            GUI.skin.font = previousFont;
        }

        private void ShowResult(global::BattleResult result)
        {
            resultText = result == global::BattleResult.Victory ? "승리" : "패배";
        }

        private void OnDestroy()
        {
            if (enemy != null)
                enemy.OnIntentRefreshRequested -= HandleIntentRefresh;

            if (battleController != null)
                battleController.BattleEnded -= ShowResult;
        }
    }
}
