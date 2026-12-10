using TMPro;
using UnityEngine;

namespace EnemyTesting
{
    [AddComponentMenu("Enemy/Test/Enemy Pattern Test")]
    public class EnemyPatternTest : MonoBehaviour
    {
        [SerializeField, Min(1)] private int targetMaxHp = 100;
        [SerializeField] private TextMeshPro intentText;

        private EnemySamplePattern pattern;
        private string lastAction;
        private EnemyController enemy;
        private TextMeshPro enemyHpText;
        private TextMeshPro playerHpText;
        private int playerMaxHp;
        private float shownEnemyHp = float.NaN;
        private float shownEnemyMaxHp = float.NaN;
        private int shownEnemyBlock = -1;

        private void Start()
        {
            playerHpText = CreateHpText(transform, "Player HP");
            if (intentText != null)
                enemy = intentText.GetComponentInParent<EnemyController>();

            if (enemy != null)
                enemyHpText = CreateHpText(enemy.transform, "Enemy HP");

            ResetPattern();
        }

        public void EndPlayerTurn()
        {
            if (pattern == null || pattern.TargetHp <= 0 ||
                (enemy != null && enemy.NowHp <= 0f))
                return;

            int previousTurn = pattern.TurnNumber;
            Step action = pattern.EndTurn();
            lastAction = $"Enemy turn {previousTurn}: {action.Describe()}";
            UpdatePlayerHp();

            if (pattern.TargetHp == 0)
            {
                if (intentText != null)
                    intentText.text = "Player defeated";

                Destroy(gameObject);
                return;
            }

            UpdateIntent();
        }

        public void ResetPattern()
        {
            playerMaxHp = Mathf.Max(1, targetMaxHp);
            pattern = new EnemySamplePattern(playerMaxHp);
            lastAction = "No action yet";
            UpdatePlayerHp();
            UpdateIntent();
        }

        private void LateUpdate()
        {
            if (enemyHpText == null || enemy == null ||
                pattern == null ||
                (shownEnemyHp == enemy.NowHp && shownEnemyMaxHp == enemy.MaxHp &&
                 shownEnemyBlock == pattern.EnemyBlock))
                return;

            shownEnemyHp = enemy.NowHp;
            shownEnemyMaxHp = enemy.MaxHp;
            shownEnemyBlock = pattern.EnemyBlock;
            string block = shownEnemyBlock > 0 ? $" ({shownEnemyBlock})" : "";
            enemyHpText.text = $"HP {shownEnemyHp:0.##} / {shownEnemyMaxHp:0.##}{block}";
        }

        private void UpdatePlayerHp()
        {
            if (playerHpText != null)
                playerHpText.SetText("HP {0} / {1}", pattern.TargetHp, playerMaxHp);
        }

        private TextMeshPro CreateHpText(Transform owner, string objectName)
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
            if (intentText != null)
                intentText.text = pattern.GetIntent().Describe();
        }

        private void OnGUI()
        {
            if (pattern == null)
                return;

            GUILayout.BeginArea(new Rect(16, 16, 320, 230), GUI.skin.box);
            GUILayout.Label($"Player Turn {pattern.TurnNumber}");
            GUILayout.Label($"Enemy intent: {pattern.GetIntent().Describe()}");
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
