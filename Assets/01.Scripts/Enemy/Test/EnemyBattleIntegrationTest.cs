using System.Collections.Generic;
using System.Reflection;
using System.Text;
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

        private List<(BattleUnit Unit, PartyMember Member)> playerParty;
        private Dictionary<EnemyController, BattleUnit> enemyUnits;
        private List<(EnemyController Enemy, EnemyIntent Intent)> enemyIntents;
        private MethodInfo checkBattleEnd;
        private bool initialized;
        private bool ownsSpawnedEnemies;
        private bool applyingPlayerAction;
        private bool refreshingIntents;
        private string resultText = "";
        private Vector2 scrollPosition;

        private readonly List<EnemyController> spawnResults = new(5);
        private readonly List<string> enemyNames = new(5);
        private readonly List<(BattleUnit Unit, PartyMember Member)> initialPlayers = new(1);
        private readonly List<(EnemyController Enemy, EnemyIntent Intent)> preparedIntents = new(5);
        private readonly StringBuilder statusBuilder = new(256);

        private void Start()
        {
            if (battleController == null || setup == null || spawner == null ||
                encounter == null || playerHealth == null || statusText == null || diceTray == null)
            {
                Fail("적 전투 연동 테스트의 참조를 확인하세요.");
                return;
            }

            CharacterData character = setup.Player;
            if (character == null || character.maxHp <= 0 || character.startingSkills == null ||
                encounter.enemySpawnDatas == null || encounter.enemySpawnDatas.Count == 0 ||
                battleController.State != BattleState.None)
            {
                Fail("아군 데이터와 인카운터, 전투 시작 전 상태를 확인하세요.");
                return;
            }

            // 전투 담당 코드는 수정하지 않고 테스트에서만 내부 등록 경로를 연결합니다.
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo partyField = typeof(BattleController).GetField("playerParty", flags);
            FieldInfo unitsField = typeof(BattleController).GetField("enemyUnits", flags);
            FieldInfo intentsField = typeof(BattleController).GetField("enemyIntents", flags);
            MethodInfo initializeBattle = typeof(BattleController).GetMethod("InitializeBattle", flags);
            checkBattleEnd = typeof(BattleController).GetMethod("CheckBattleEnd", flags);
            if (partyField == null || unitsField == null || intentsField == null ||
                initializeBattle == null || checkBattleEnd == null)
            {
                Fail("전투의 적 등록 및 상태 조회 경로를 확인하세요.");
                return;
            }

            if (!spawner.TrySpawn(encounter, spawnResults))
            {
                Fail("적 스폰 실패. 프리팹과 스폰 위치를 확인하세요.");
                return;
            }

            ownsSpawnedEnemies = true;
            enemyNames.Clear();
            foreach (EnemyController enemy in spawnResults)
            {
                enemyNames.Add(enemy.name.Replace("(Clone)", ""));
                ConfigureTestVisuals(enemy);
            }

            initialPlayers.Clear();
            initialPlayers.Add((new BattleUnit(0, character.maxHp), new PartyMember(character, 0)));
            battleController.BattleEnded += ShowResult;
            playerHealth.Initialize(healthFont);
            initializeBattle.Invoke(battleController, new object[] { initialPlayers, spawnResults });

            playerParty = partyField.GetValue(battleController)
                as List<(BattleUnit Unit, PartyMember Member)>;
            enemyUnits = unitsField.GetValue(battleController)
                as Dictionary<EnemyController, BattleUnit>;
            enemyIntents = intentsField.GetValue(battleController)
                as List<(EnemyController Enemy, EnemyIntent Intent)>;
            if (playerParty == null || playerParty.Count != 1 || enemyUnits == null ||
                enemyIntents == null || enemyUnits.Count != spawnResults.Count ||
                battleController.State != BattleState.PlayerTurn)
            {
                Fail("전투 초기화 실패. Console과 연결 데이터를 확인하세요.");
                spawner.DespawnAll();
                ownsSpawnedEnemies = false;
                return;
            }

            foreach (EnemyController enemy in spawnResults)
            {
                enemy.OnIntentRefreshRequested += HandleIntentRefresh;
                enemy.OnDeathCompleted += HandleEnemyDeath;
            }
            diceTray.SetTryUseSkillHandler(TryUseSkill);
            initialized = true;
            RefreshIntents();
            UpdateDisplay();
        }

        private void ConfigureTestVisuals(EnemyController enemy)
        {
            // 프리팹 내부에 남은 배치 오프셋은 테스트 인스턴스에서만 보정합니다.
            SpriteRenderer sprite = enemy.GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
            {
                Vector3 offset = enemy.transform.InverseTransformPoint(sprite.bounds.center);
                foreach (Transform child in enemy.transform)
                    child.localPosition -= offset;
            }

            // 테스트 전용 폰트를 인스턴스에만 적용하고 원본 프리팹은 유지합니다.
            FieldInfo fontField = typeof(TestEnemyController).GetField(
                "healthFont", BindingFlags.Instance | BindingFlags.NonPublic);
            if (enemy is TestEnemyController && fontField != null)
                fontField.SetValue(enemy, healthFont);

            foreach (TMP_Text text in enemy.GetComponentsInChildren<TMP_Text>(true))
            {
                if (healthFont != null)
                    text.font = healthFont;
            }
        }

        public bool TryUseSkill(int dieId, int slotId)
        {
            if (!CanUsePlayerAction())
                return false;

            bool success;
            applyingPlayerAction = true;
            try
            {
                success = battleController.TryUseSkill(dieId, slotId);
            }
            finally
            {
                applyingPlayerAction = false;
            }

            if (battleController.State == BattleState.PlayerTurn)
                RefreshIntents();
            return success;
        }

        private void HandleIntentRefresh(EnemyController enemy)
        {
            if (applyingPlayerAction || refreshingIntents)
                return;
            RefreshIntents();
        }

        private void HandleEnemyDeath(EnemyController enemy)
        {
            // 전투 측은 죽은 BattleUnit을 유지하며 IsDead로 건너뜁니다.
            // 순회 중 목록이나 딕셔너리를 제거하지 않습니다.
            if (!applyingPlayerAction && battleController.State == BattleState.PlayerTurn)
            {
                bool ended = (bool)checkBattleEnd.Invoke(battleController, null);
                if (!ended)
                    RefreshIntents();
            }
        }

        private bool RefreshIntents()
        {
            if (!initialized || battleController.State != BattleState.PlayerTurn)
                return false;
            if (refreshingIntents)
                return true;

            refreshingIntents = true;
            try
            {
                preparedIntents.Clear();
                foreach (EnemyController enemy in spawnResults)
                {
                    if (enemy == null || !enemyUnits.TryGetValue(enemy, out BattleUnit unit) || unit.IsDead)
                        continue;
                    enemy.RefreshPhase();
                    if (!enemy.TryGetIntent(enemy.TurnNumber, playerParty[0].Unit.Id,
                        out EnemyIntent intent))
                    {
                        enemyIntents.Clear();
                        foreach (EnemyController other in spawnResults)
                            if (other != null)
                                other.ClearIntent();
                        Fail("행동 예고 갱신 실패. 테스트를 초기화하세요.");
                        return false;
                    }
                    preparedIntents.Add((enemy, intent));
                }
                enemyIntents.Clear();
                enemyIntents.AddRange(preparedIntents);
                foreach (var entry in preparedIntents)
                    entry.Enemy.ShowIntent(entry.Intent);
                return true;
            }
            finally
            {
                refreshingIntents = false;
            }
        }

        private bool CanUsePlayerAction()
        {
            return initialized && battleController.State == BattleState.PlayerTurn;
        }

        private int GetFrontLivingIndex()
        {
            for (int i = 0; i < spawnResults.Count; i++)
                if (TryGetLivingEnemy(i, out _, out _))
                    return i;
            return -1;
        }

        private bool TryGetLivingEnemy(int index, out EnemyController enemy, out BattleUnit unit)
        {
            enemy = null;
            unit = null;
            if (enemyUnits == null || index < 0 || index >= spawnResults.Count)
                return false;
            enemy = spawnResults[index];
            return enemy != null && enemyUnits.TryGetValue(enemy, out unit) && !unit.IsDead;
        }

        public void StunEnemy() => StunEnemy(GetFrontLivingIndex());

        public void StunEnemy(int index)
        {
            if (!CanUsePlayerAction() || !TryGetLivingEnemy(index, out EnemyController enemy, out _))
                return;
            enemy.ApplyStun();
        }

        public void DamageEnemy() => DamageEnemy(GetFrontLivingIndex());

        public void DamageEnemy(int index)
        {
            if (!CanUsePlayerAction() ||
                !TryGetLivingEnemy(index, out EnemyController enemy, out BattleUnit unit))
                return;

            applyingPlayerAction = true;
            try
            {
                unit.TakeDamage(5);
                EnemyUnitState state = enemy.GetUnitData();
                state.maxHp = unit.MaxHP;
                state.nowHp = unit.CurrentHP;
                state.block = unit.Block;
                state.attackBonus = unit.AttackBonus;
                state.damageTakenMultiplier = unit.DamageTakenMultiplier;
                enemy.ApplyUnitState(state);
            }
            finally
            {
                applyingPlayerAction = false;
            }

            bool ended = (bool)checkBattleEnd.Invoke(battleController, null);
            if (!ended)
                RefreshIntents();
            UpdateDisplay();
        }

        public void EndPlayerTurn()
        {
            if (CanUsePlayerAction() && RefreshIntents())
                battleController.EndPlayerTurn();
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

        private void LateUpdate()
        {
            if (initialized)
                UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (playerParty == null || playerParty.Count == 0)
                return;
            BattleUnit player = playerParty[0].Unit;
            playerHealth.ShowHealth(player.CurrentHP, player.MaxHP, player.Block);
            playerHealth.gameObject.SetActive(!player.IsDead);
            statusBuilder.Clear();
            statusBuilder.Append("상태: ").Append(battleController.State).Append(' ').Append(resultText);
            statusBuilder.Append("\n플레이어 ").Append(player.CurrentHP).Append('/').Append(player.MaxHP)
                .Append(" (").Append(player.Block).Append(')');
            for (int i = 0; i < spawnResults.Count; i++)
            {
                EnemyController enemy = spawnResults[i];
                statusBuilder.Append("\n").Append(enemyNames[i]).Append(": ");
                if (ReferenceEquals(enemy, null) || !enemyUnits.TryGetValue(enemy, out BattleUnit unit) || unit.IsDead)
                    statusBuilder.Append("사망");
                else
                    statusBuilder.Append(unit.CurrentHP).Append('/').Append(unit.MaxHP)
                        .Append(" (").Append(unit.Block).Append(')');
            }
            statusText.text = statusBuilder.ToString();
        }

        private void OnGUI()
        {
            if (statusText == null)
                return;
            Font previousFont = GUI.skin.font;
            if (healthFont != null && healthFont.sourceFontFile != null)
                GUI.skin.font = healthFont.sourceFontFile;
            float panelHeight = Mathf.Clamp(Screen.height - 190, 140, 350);
            GUILayout.BeginArea(new Rect(16, 170, 380, panelHeight), GUI.skin.box);
            scrollPosition = GUILayout.BeginScrollView(scrollPosition);
            GUILayout.Label("주사위 공격은 가장 앞의 생존 적을 공격합니다.");
            GUILayout.Label("아래 버튼으로 각 적의 기절·페이즈를 확인하세요.");
            for (int i = 0; i < spawnResults.Count; i++)
            {
                GUILayout.Space(6);
                GUILayout.Label(enemyNames[i]);
                GUI.enabled = CanUsePlayerAction() && TryGetLivingEnemy(i, out _, out _);
                if (GUILayout.Button("피해 5")) DamageEnemy(i);
                if (GUILayout.Button("기절 1회")) StunEnemy(i);
            }
            GUI.enabled = true;
            if (GUILayout.Button("테스트 처음부터")) RestartTest();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.skin.font = previousFont;
        }

        private void Fail(string message)
        {
            initialized = false;
            if (statusText != null)
                statusText.text = message;
            Debug.LogError(message, this);
        }

        private void ShowResult(global::BattleResult result)
        {
            resultText = result == global::BattleResult.Victory ? "승리" : "패배";
        }

        private void OnDestroy()
        {
            foreach (EnemyController enemy in spawnResults)
            {
                if (enemy == null) continue;
                enemy.OnIntentRefreshRequested -= HandleIntentRefresh;
                enemy.OnDeathCompleted -= HandleEnemyDeath;
            }
            if (battleController != null)
                battleController.BattleEnded -= ShowResult;
            if (ownsSpawnedEnemies && spawner != null)
                spawner.DespawnAll();
        }
    }
}
