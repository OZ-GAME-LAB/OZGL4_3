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

        private TestEnemyController pattern => enemy;
        private string lastAction;
        private TestEnemyController enemy;
        private TextMeshPro playerHpText;
        private int playerMaxHp;

        private void Start()
        {
            playerHpText = CreateHpText(transform, "Player HP", intentText);
            if (intentText != null)
                enemy = intentText.GetComponentInParent<TestEnemyController>();

            if (enemy == null)
            {
                Debug.LogWarning("Connect a TestEnemyController through Intent Text.", this);
                enabled = false;
                return;
            }

            ResetPattern();
        }

        public void EndPlayerTurn()
        {
            if (pattern == null || pattern.TargetHp <= 0 ||
                (enemy != null && enemy.NowHp <= 0f))
                return;

            int previousTurn = pattern.TurnNumber;
            enemy.ExecuteNextAction(currentIntent);
            lastAction = $"Enemy turn {previousTurn}: {currentIntent.type}, value {currentIntent.value}, count {currentIntent.count}";
            UpdatePlayerHp();

            if (pattern.TargetHp == 0)
            {
                enemy.ShowPlayerDefeated();

                Destroy(gameObject);
                return;
            }

            UpdateIntent();
        }

        public void ResetPattern()
        {
            playerMaxHp = Mathf.Max(1, targetMaxHp);
            enemy.ResetPattern(playerMaxHp);
            lastAction = "No action yet";
            UpdatePlayerHp();
            UpdateIntent();
        }

        private void UpdatePlayerHp()
        {
            if (playerHpText != null)
                playerHpText.SetText("HP {0} / {1}", pattern.TargetHp, playerMaxHp);
        }

        internal static TextMeshPro CreateHpText(Transform owner, string objectName, TextMeshPro intentText)
        {
            var label = new GameObject(objectName).AddComponent<TextMeshPro>();
            label.transform.SetParent(owner, false);
            SpriteRenderer sprite = owner.GetComponentInChildren<SpriteRenderer>();

            if (sprite != null)
            {
                Bounds bounds = sprite.bounds;
                label.transform.position = new Vector3(
                    bounds.center.x, bounds.min.y - 0.25f, bounds.center.z);
                label.sortingLayerID = sprite.sortingLayerID;
                label.sortingOrder = sprite.sortingOrder + 1;
            }
            else
            {
                label.transform.localPosition = Vector3.down;
            }

            if (intentText != null)
                label.font = intentText.font;

            label.fontSize = 4f;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(4f, 0.6f);
            return label;
        }

        private void UpdateIntent()
        {
            currentIntent = enemy.GetIntent(enemy.TurnNumber, targetId);
            enemy.ShowIntent(currentIntent);
        }

        private void OnGUI()
        {
            if (enemy == null || pattern == null)
                return;

            GUILayout.BeginArea(new Rect(16, 16, 320, 230), GUI.skin.box);
            GUILayout.Label($"Player Turn {pattern.TurnNumber}");
            GUILayout.Label($"Enemy intent: {currentIntent.type}, value : value {currentIntent.value}, count {currentIntent.count}");
            GUILayout.Label($"Last action: {lastAction}");
            GUILayout.Label($"Player HP: {pattern.TargetHp} / {playerMaxHp}");
            GUILayout.Label($"Enemy Block: {pattern.EnemyBlock}");
            GUILayout.Label($"Enemy Attack Bonus: +{pattern.EnemyAttackBonus}");

            if (GUILayout.Button("End Player Turn"))
                EndPlayerTurn();

            if (GUILayout.Button("Reset"))
                ResetPattern();

            GUILayout.EndArea();
        }
    }
}
