using System.Collections.Generic;
using System.Reflection;
using OZGL.Progression;
using TMPro;
using UnityEngine;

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

        private EnemyController enemy;
        private List<(BattleUnit Unit, PartyMember Member)> playerParty;
        private string resultText = "";

        private readonly List<EnemyController> spawnResults = new(5);

        private void Start()
        {
            if (battleController == null || setup == null || spawner == null || encounter == null ||
                playerHealth == null || statusText == null)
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
            if (partyField == null || enemyField == null)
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

            if (playerParty == null || playerParty.Count != 1 ||
                battleController.State != BattleState.PlayerTurn)
            {
                statusText.text = "전투 초기화 실패. Console과 연결된 데이터를 확인하세요.";
                spawner.DespawnAll();
                enabled = false;
                return;
            }

            UpdateDisplay();
        }

        private void LateUpdate()
        {
            if (playerParty != null && playerParty.Count == 1)
                UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            BattleUnit player = playerParty[0].Unit;
            playerHealth.ShowHealth(player.CurrentHP, player.MaxHP, player.Block);
            playerHealth.gameObject.SetActive(!player.IsDead);
            statusText.text = $"상태: {battleController.State} {resultText}\n" +
                $"플레이어 {player.CurrentHP}/{player.MaxHP} ({player.Block}) / " +
                $"적 {enemy.NowHp}/{enemy.MaxHp} ({enemy.EnemyBlock})";
        }

        private void ShowResult(global::BattleResult result)
        {
            resultText = result == global::BattleResult.Victory ? "승리" : "패배";
        }

        private void OnDestroy()
        {
            if (battleController != null)
                battleController.BattleEnded -= ShowResult;
        }
    }
}
