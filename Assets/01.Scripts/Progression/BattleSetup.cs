using System;
using UnityEngine;

namespace OZGL.Progression
{
    [CreateAssetMenu(fileName = "BattleSetup", menuName = "OZGL/Battle Setup")]
    public sealed class BattleSetup : ScriptableObject
    {
        [Serializable]
        public struct Combatant
        {
            [SerializeField] private string displayName;
            [SerializeField, Min(1)] private int startingHealth;

            public string DisplayName => displayName;
            public int StartingHealth => startingHealth;
        }

        [SerializeField] private Combatant player;
        [SerializeField] private Combatant enemy;

        public Combatant Player => player;
        public Combatant Enemy => enemy;
    }
}
