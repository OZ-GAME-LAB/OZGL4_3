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
            ResetPattern();
        }

        public void EndPlayerTurn()
        {
            if (player == null || player.IsDead || enemy == null || enemy.NowHp <= 0f)
                return;

            int previousTurn = enemy.TurnNumber;
            if (!enemy.ExecuteNextAction(currentIntent, player))
                return;
            lastAction = $"적 {previousTurn}턴: {currentIntent.type}, 수치 {currentIntent.value}, 횟수 {currentIntent.count}";
            if (player.IsDead)
            {
                if (intentText != null)
                    intentText.text = "";
                return;
            }

            UpdateIntent();
        }

        public void ResetPattern()
        {
            player.Initialize(targetId, targetMaxHp, intentText != null ? intentText.font : null);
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
