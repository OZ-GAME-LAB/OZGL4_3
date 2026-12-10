using TMPro;
using UnityEngine;

namespace EnemyTesting
{
    public class TestEnemyController : EnemyController
    {
        public int TurnNumber { get; private set; } = 1;
        public int TargetHp { get; private set; }
        public int EnemyBlock { get; private set; }
        public int EnemyAttackBonus { get; private set; }
        public float NowHp => stats?.NowHp ?? 0f;
        public float MaxHp => stats?.MaxHp ?? 0f;

        private TextMeshPro hpText;
        private float shownHp = float.NaN;
        private int shownBlock = -1;

        private void Start()
        {
            hpText = EnemyPatternTest.CreateHpText(transform, "Enemy HP", intentText);
        }

        public void ResetPattern(int playerMaxHp)
        {
            actionQueue.Clear();
            actionQueue.Enqueue(SingleAttackPattern.Action);
            actionQueue.Enqueue(GainBlockPattern.Action);
            actionQueue.Enqueue(DoubleAttackPattern.Action);
            actionQueue.Enqueue(RaiseAttackPattern.Action);
            TurnNumber = 1;
            TargetHp = Mathf.Max(1, playerMaxHp);
            EnemyBlock = 0;
            EnemyAttackBonus = 0;
        }

        public override EnemyIntent GetIntent(int turnNumber, int targetId)
        {
            EnemyIntent intent = base.GetIntent(turnNumber, targetId);

            if (intent.type == EnemyActionType.Attack && intent.count > 0)
                intent.value += EnemyAttackBonus;

            return intent;
        }

        public void ExecuteNextAction(EnemyIntent intent)
        {
            if (actionQueue.Count == 0 || TargetHp <= 0 || NowHp <= 0f)
                return;

            EnemyBlock = 0;

            int value = Mathf.Max(0, Mathf.RoundToInt(intent.value));

            switch (intent.type)
            {
                case EnemyActionType.Attack:
                    for (int hit = 0; hit < intent.count; hit++)
                        TargetHp = Mathf.Max(0, TargetHp - value);
                    break;

                case EnemyActionType.Defend:
                    EnemyBlock += value;
                    break;

                case EnemyActionType.Buff:
                    EnemyAttackBonus += value;
                    break;
            }

            AdvancePattern();
            TurnNumber++;
        }

        public void ShowPlayerDefeated()
        {
            if (intentText != null)
                intentText.text = "Player defeated";
        }

        private void LateUpdate()
        {
            if (hpText == null ||
                (shownHp == NowHp && shownBlock == EnemyBlock))
                return;

            shownHp = NowHp;
            shownBlock = EnemyBlock;
            string block = shownBlock > 0 ? $" ({shownBlock})" : "";
            hpText.text = $"HP {NowHp:0.##} / {MaxHp:0.##}{block}";
        }
    }
}
