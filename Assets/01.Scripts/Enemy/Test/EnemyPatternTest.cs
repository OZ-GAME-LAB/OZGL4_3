using TMPro;
using UnityEngine;

namespace EnemyTesting
{
    [AddComponentMenu("Enemy/Test/Enemy Pattern Test")]
    public class EnemyPatternTest : MonoBehaviour
    {
        [SerializeField, Min(1)] private int targetMaxHp = 100;
        [SerializeField] private TextMeshPro intentText;
        [SerializeField] private int targetId = 0;

        private EnemyIntent currentIntent;
        private string lastAction;
        private TestEnemyController enemy;
        private TestPlayerController player;

        private BattleUnit playerUnit;
        private BattleUnit enemyUnit;

        private EnemyUnitState initialEnemyState;
        private EnemyUnitState enemyState;

        private bool hasIntent;

        private void Start()
        {
            if (intentText != null)
                enemy = intentText.GetComponentInParent<TestEnemyController>();

            if (enemy == null)
            {
                Debug.LogWarning("Intent Text에 테스트 적의 예고 텍스트를 연결하세요.", this);
                enabled = false;
                return;
            }

            player = GetComponent<TestPlayerController>();
            if (player == null)
                player = gameObject.AddComponent<TestPlayerController>();

            initialEnemyState = enemy.GetUnitData();

            ResetPattern();
        }

        public void DamageEnemy(int damage)
        {
            if (enemyUnit == null || enemyUnit.IsDead || damage <= 0)
                return;

            int appliedDamage = Mathf.Max(0, Mathf.RoundToInt(damage * enemyState.damageTakenMultiplier));

            enemyUnit.TakeDamage(appliedDamage);
            SyncEnemyState();

            if (enemyUnit.IsDead)
            {
                hasIntent = false;
                return;
            }

            // 공격력 등 행동에 영향을 주는 상태가 바뀔 경우도 고려
            UpdateIntent();
        }

        public void EndPlayerTurn()
        {
            if (!hasIntent || enemy == null || playerUnit == null || enemyUnit == null || playerUnit.IsDead || enemyUnit.IsDead)
                return;

            if (currentIntent.type == EnemyActionType.Attack)
            {
                if (currentIntent.targetId != playerUnit.Id ||
                    currentIntent.count < 1)
                    return;
            }

            int previousTurn = enemy.TurnNumber;

            // 이전 방어도 초기화
            enemyUnit.ResetBlock();

            if (!EnemyActionExecutor.Execute(currentIntent, enemyUnit, playerUnit))
                return;

            SyncEnemyState();

            // 플레이어 표시와 사망 처리 갱신
            player.ApplyBattleHealth(playerUnit.CurrentHP, playerUnit.MaxHP);

            lastAction = $"적 {previousTurn}턴: {currentIntent.type}, " + $"수치 {currentIntent.value}, 횟수 {currentIntent.count}";

            // 행동 완료 처리
            if (!enemy.CompleteAction(currentIntent.actionId))
            {
                hasIntent = false;
                Utils.LogWarning<EnemyPatternTest>("적 행동 완료 처리 실패");
                return;
            }

            hasIntent = false;

            if (playerUnit.IsDead || enemyUnit.IsDead)
            {
                enemy.ClearIntent();
                return;
            }

            UpdateIntent();
        }

        public void ResetPattern()
        {
            enemyState = initialEnemyState;

            playerUnit = new BattleUnit(targetId, Mathf.Max(1, targetMaxHp));
            enemyUnit = new BattleUnit(1, enemyState.maxHp);

            // 현재 BattleUnit 생성자는 최대 HP로 시작하므로
            // 초기 HP와 방어도를 추가 반영합니다.
            enemyUnit.TakeDamage(Mathf.Max(0, enemyState.maxHp - enemyState.nowHp));

            enemyUnit.AddBlock(enemyState.block);

            player.Initialize(targetId, playerUnit.MaxHP, intentText != null ? intentText.font : null);

            player.ApplyBattleHealth(playerUnit.CurrentHP, playerUnit.MaxHP);

            enemy.ApplyUnitState(enemyState);
            enemy.ResetPattern();

            lastAction = "아직 실행한 행동 없음";
            UpdateIntent();
        }

        private void UpdateIntent()
        {
            hasIntent = enemy.TryGetIntent(enemy.TurnNumber, targetId, out currentIntent);

            if (!hasIntent)
            {
                if (intentText != null)
                    intentText.text = "";

                Utils.LogWarning<EnemyPatternTest>("사용 가능한 적 행동이 없음");
                return;
            }

            enemy.ShowIntent(currentIntent);
        }

        private void SyncEnemyState()
        {
            enemyState.maxHp = enemyUnit.MaxHP;
            enemyState.nowHp = enemyUnit.CurrentHP;
            enemyState.block = enemyUnit.Block;

            // attackBonus와 damageTakenMultiplier는
            // 현재 테스트에서 enemyState가 보관합니다.
            enemy.ApplyUnitState(enemyState);
        }

        private void OnGUI()
        {
            if (enemy == null || player == null)
                return;

            GUILayout.BeginArea(new Rect(16, 16, 320, 230), GUI.skin.box);
            GUILayout.Label($"플레이어 {enemy.TurnNumber}턴");
            GUILayout.Label($"적 행동 예고: {currentIntent.type}, 수치 {currentIntent.value}, 횟수 {currentIntent.count}");
            GUILayout.Label($"직전 행동: {lastAction}");
            GUILayout.Label($"플레이어 체력: {player.NowHp} / {player.MaxHp}");
            GUILayout.Label($"적 방어도: {enemy.EnemyBlock}");
            GUILayout.Label($"적 공격력 보정: +{enemy.EnemyAttackBonus}");

            if (GUILayout.Button("플레이어 턴 종료"))
                EndPlayerTurn();

            if (GUILayout.Button("초기화"))
                ResetPattern();

            GUILayout.EndArea();
        }
    }
}
