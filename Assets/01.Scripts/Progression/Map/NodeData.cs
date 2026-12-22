using System;
using System.Collections.Generic;
using UnityEngine;

namespace OZGL.Progression
{
    [Serializable]
    public sealed class NodeData
    {
        [SerializeField, Min(0)] private int nodeId;
        [SerializeField] private NodeType nodeType;
        [SerializeField, Tooltip("노드맵 시작점 기준 UI 좌표")] private Vector2 position;
        [SerializeField] private List<int> nextNodeIds = new();
        [SerializeField, Tooltip("일반, 엘리트, 보스 전투에 사용할 몬스터 조합")]
        private EnemyEncounterData encounter;

        public int NodeId => nodeId;
        public NodeType Type => nodeType;
        public Vector2 Position => position;
        public IReadOnlyList<int> NextNodeIds => nextNodeIds;
        public EnemyEncounterData Encounter => encounter;
        public bool IsBattle => nodeType is NodeType.Battle or NodeType.Elite or NodeType.Boss;
    }
}
