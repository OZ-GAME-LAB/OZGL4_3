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
        public bool IsConfigured => player != null && HasEnemy;

        internal bool HasEnemy => enemy != null && enemyPattern != null;

        internal BattleSetup WithPlayer(CharacterData selectedPlayer)
        {
            var setup = Instantiate(this);
            setup.player = selectedPlayer;
            return setup;
        }
    }
}
