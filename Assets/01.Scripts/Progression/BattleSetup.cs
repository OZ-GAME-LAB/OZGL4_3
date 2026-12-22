using UnityEngine;

namespace OZGL.Progression
{
    [CreateAssetMenu(fileName = "BattleSetup", menuName = "OZGL/Battle Setup")]
    public sealed class BattleSetup : ScriptableObject
    {
        [SerializeField] private CharacterData player;
        [SerializeField] private EnemyBaseData enemy;
        [SerializeField] private EnemyPatternData enemyPattern;

        public CharacterData Player => player;
        public EnemyBaseData Enemy => enemy;
        public EnemyPatternData EnemyPattern => enemyPattern;
        public bool IsConfigured => player != null && EnemyConfigurationError == null;

        internal string EnemyConfigurationError
        {
            get
            {
                if (enemy == null)
                    return "BattleSetup에 적 데이터를 연결하세요.";
                if (enemy.maxHp <= 0)
                    return "적의 최대 HP는 1 이상이어야 합니다.";
                if (enemyPattern == null)
                    return "BattleSetup에 적 행동 패턴을 연결하세요.";
                if (enemyPattern.actions == null || enemyPattern.actions.Count == 0)
                    return "적 행동 패턴에 행동을 하나 이상 등록하세요.";

                return null;
            }
        }

        internal BattleSetup WithPlayer(CharacterData selectedPlayer)
        {
            var setup = Instantiate(this);
            setup.player = selectedPlayer;
            return setup;
        }
    }
}
