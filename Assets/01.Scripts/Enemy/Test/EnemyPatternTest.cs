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

        public void EndPlayerTurn()
        {
            if (enemy == null || playerUnit == null || enemyUnit == null)
                return;

            if (playerUnit.IsDead || enemyUnit.IsDead)
                return;

            int previousTurn = enemy.TurnNumber;

            // 이전 적 행동에서 얻은 방어도 만료
            enemyUnit.ResetBlock();

            switch (currentIntent.type)
            {
                case EnemyActionType.Attack:
                    if (currentIntent.targetId != playerUnit.Id ||
                        currentIntent.count < 1)
                        return;

                    int damage = Mathf.Max(
                        0,
                        Mathf.RoundToInt(currentIntent.value));

                    for (int i = 0; i < currentIntent.count; i++)
                    {
                        if (playerUnit.IsDead)
                            break;

                        playerUnit.TakeDamage(damage);
                    }
                    break;

                case EnemyActionType.Defend:
                    enemyUnit.AddBlock(
                        Mathf.Max(0, Mathf.RoundToInt(currentIntent.value)));
                    break;

                case EnemyActionType.Buff:
                    enemyState.attackBonus +=
                        Mathf.Max(0f, currentIntent.value);
                    break;

                default:
                    Debug.LogWarning("아직 구현하지 않은 행동입니다.", this);
                    return;
            }

            // 계산한 최종 적 상태를 D에 전달
            enemyState.maxHp = enemyUnit.MaxHP;
            enemyState.nowHp = enemyUnit.CurrentHP;
            enemyState.block = enemyUnit.Block;

            enemy.ApplyUnitState(enemyState);
            enemy.CompleteAction();

            lastAction =
                $"적 {previousTurn}턴: {currentIntent.type}, " +
                $"수치 {currentIntent.value}, 횟수 {currentIntent.count}";

            // 플레이어도 계산 결과로 표시 갱신
            player.ApplyBattleHealth(playerUnit.CurrentHP, playerUnit.MaxHP);

            if (playerUnit.IsDead)
            {
                if (intentText != null)
                    intentText.text = "";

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
            currentIntent = enemy.GetIntent(enemy.TurnNumber, targetId);
            enemy.ShowIntent(currentIntent);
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
