using System;
using System.Collections.Generic;
using UnityEngine;

namespace OZGL.Progression
{
    [CreateAssetMenu(fileName = "StageData", menuName = "OZGL/Stage Data")]
    public sealed class StageData : ScriptableObject
    {
        [SerializeField, Min(1)] private int stageId = 1;
        [SerializeField] private string stageName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite stageImage;
        [SerializeField, Min(0)] private int startNodeId;
        [SerializeField] private List<NodeData> nodes = new();

        [Header("전투 승리 기본 보상")]
        [SerializeField] private RewardData battleReward;
        [SerializeField] private RewardData eliteReward;
        [SerializeField] private RewardData bossReward;

        public int StageId => stageId;
        public string StageName => stageName;
        public string Description => description;
        public Sprite StageImage => stageImage;
        public int StartNodeId => startNodeId;
        public IReadOnlyList<NodeData> Nodes => nodes;

        public NodeData GetNode(int nodeId)
        {
            return nodes?.Find(node => node != null && node.NodeId == nodeId);
        }

        public RewardData GetReward(int nodeId)
        {
            var node = GetNode(nodeId);
            if (node == null || !node.IsBattle)
                return null;
            if (node.RewardOverride != null)
                return node.RewardOverride;

            return node.Type switch
            {
                NodeType.Battle => battleReward,
                NodeType.Elite => eliteReward,
                NodeType.Boss => bossReward,
                _ => null
            };
        }

        // 편집 중인 맵의 유효성과 현재 버전에서 실제로 진행할 수 있는지 구분한다.
        public string GetLaunchError()
        {
            var error = GetValidationError();
            if (error != null)
                return error;

            foreach (var node in nodes)
            {
                if (node.Type == NodeType.Start)
                    continue;
                if (!node.IsBattle)
                    return "아직 지원하지 않는 노드가 있습니다.";
                var enemies = node.Encounter.enemySpawnDatas;
                if (enemies == null || enemies.Count == 0 || enemies.Exists(entry => entry.prefab == null))
                    return $"노드 {node.NodeId}의 몬스터 구성을 확인하세요.";
                var reward = GetReward(node.NodeId);
                if (reward != null && reward.GetValidationError() is string rewardError)
                    return $"노드 {node.NodeId}의 {rewardError}";
            }

            return null;
        }

        // 모든 분기가 보스로 끝나는 고정형 맵을 검사한다.
        public string GetValidationError()
        {
            if (stageId < 1)
                return "스테이지 ID는 1 이상이어야 합니다.";
            if (nodes == null || nodes.Count == 0)
                return "시작 노드와 보스 노드를 등록하세요.";

            var byId = new Dictionary<int, NodeData>();
            bool hasBoss = false;
            foreach (var node in nodes)
            {
                if (node == null || node.NodeId < 0)
                    return "모든 노드에 0 이상의 ID를 지정하세요.";
                if (!byId.TryAdd(node.NodeId, node))
                    return $"노드 ID {node.NodeId}가 중복됩니다.";
                if (!Enum.IsDefined(typeof(NodeType), node.Type))
                    return $"노드 {node.NodeId}의 종류가 올바르지 않습니다.";
                if (node.Type == NodeType.Start && node.NodeId != startNodeId)
                    return $"시작 노드 {node.NodeId}가 시작 ID {startNodeId}와 다릅니다.";
                if (node.IsBattle && node.Encounter == null)
                    return $"전투 노드 {node.NodeId}에 몬스터 조합을 연결하세요.";

                hasBoss |= node.Type == NodeType.Boss;
            }

            if (!byId.TryGetValue(startNodeId, out var start) || start.Type != NodeType.Start)
                return $"시작 ID {startNodeId}에 해당하는 시작 노드가 없습니다.";
            if (!hasBoss)
                return "보스 노드가 필요합니다.";

            var visiting = new HashSet<int>();
            var visited = new HashSet<int>();
            string error = CheckPath(start);
            if (error != null)
                return error;

            foreach (var node in nodes)
                if (!visited.Contains(node.NodeId))
                    return $"시작점에서 노드 {node.NodeId}에 도달할 수 없습니다.";

            return null;

            string CheckPath(NodeData node)
            {
                int id = node.NodeId;
                // 이미 검사가 끝난 합류 지점은 순환이 아니다.
                if (visited.Contains(id))
                    return null;
                if (!visiting.Add(id))
                    return $"노드 {id}로 돌아오는 순환 경로가 있습니다.";

                var nextIds = node.NextNodeIds;
                bool hasNext = nextIds != null && nextIds.Count > 0;
                if (node.Type == NodeType.Boss && hasNext)
                    return $"보스 노드 {id}에는 다음 경로를 연결할 수 없습니다.";
                if (node.Type != NodeType.Boss && !hasNext)
                    return $"노드 {id}에서 보스로 가는 경로가 끊겼습니다.";

                if (hasNext)
                {
                    var links = new HashSet<int>();
                    foreach (int nextId in nextIds)
                    {
                        if (id == nextId)
                            return $"노드 {id}가 자기 자신과 연결되어 있습니다.";
                        if (!links.Add(nextId))
                            return $"노드 {id}에서 {nextId}로 가는 연결이 중복됩니다.";
                        if (!byId.TryGetValue(nextId, out var next))
                            return $"노드 {id}가 존재하지 않는 노드 {nextId}와 연결되어 있습니다.";

                        string pathError = CheckPath(next);
                        if (pathError != null)
                            return pathError;
                    }
                }

                visiting.Remove(id);
                visited.Add(id);
                return null;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            string error = GetValidationError();
            if (error != null)
                Debug.LogWarning($"[스테이지 {stageId}] {error}", this);
        }
#endif
    }
}
