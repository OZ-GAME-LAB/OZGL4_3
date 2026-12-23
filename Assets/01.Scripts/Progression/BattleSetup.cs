using System.Collections.Generic;
using UnityEngine;

namespace OZGL.Progression
{
    [CreateAssetMenu(fileName = "BattleSetup", menuName = "OZGL/Battle Setup")]
    public sealed class BattleSetup : ScriptableObject
    {
        [SerializeField] private CharacterData player;
        [SerializeField] private EnemyBaseData enemy;
        [SerializeField] private EnemyPatternData enemyPattern;

        // 런에서 확정한 편성 순서. 기존 단일 캐릭터 전투에는 첫 번째 파티원을 전달한다.
        public IReadOnlyList<RunPartyMember> PartyMembers => Run?.PartyMembers ?? System.Array.Empty<RunPartyMember>();
        public CharacterData Player => player;
        public int PlayerCurrentHp => RunPlayer?.CurrentHp ?? (player != null ? player.maxHp : 0);
        internal RunPartyMember RunPlayer { get; private set; }
        internal RunData Run { get; private set; }
        public EnemyEncounterData Encounter { get; private set; }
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

        internal BattleSetup ForRun(RunData run)
        {
            var setup = Instantiate(this);
            setup.Run = run;
            if (run.Stage != null && run.CurrentNodeId is int nodeId)
                setup.Encounter = run.Stage.GetNode(nodeId).Encounter;
            setup.RunPlayer = run.PartyMembers[0];
            setup.player = setup.RunPlayer.Data;
            return setup;
        }
    }
}
