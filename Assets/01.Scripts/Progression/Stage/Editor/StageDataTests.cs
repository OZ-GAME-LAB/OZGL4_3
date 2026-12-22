using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OZGL.Progression.Tests
{
    public class StageDataTests
    {
        [Test]
        public void FirstStageHasPlayableBranchesAndEncounterReferences()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageData>(
                "Assets/03.Data/Progression/Stage/Stage_01.asset");

            Assert.IsNotNull(stage);
            Assert.IsNull(stage.GetValidationError());
            Assert.AreEqual(1, stage.StageId);
            Assert.AreEqual(NodeType.Start, stage.GetNode(stage.StartNodeId).Type);
            Assert.IsNull(stage.GetNode(-1));
            Assert.IsTrue(System.Linq.Enumerable.Any(stage.Nodes, node => node.NextNodeIds.Count > 1));

            foreach (var node in stage.Nodes)
            {
                if (!node.IsBattle)
                    continue;

                Assert.IsNotEmpty(node.Encounter.enemySpawnDatas);
                foreach (var spawn in node.Encounter.enemySpawnDatas)
                    Assert.IsNotNull(spawn.prefab);
            }
        }

        [TestCase("stageId", 0, "스테이지 ID")]
        [TestCase("startNodeId", 9, "시작")]
        [TestCase("nodes.Array.data[1].nodeId", 0, "중복")]
        [TestCase("nodes.Array.data[1].nodeId", -1, "0 이상")]
        [TestCase("nodes.Array.data[2].nodeType", (int)NodeType.Rest, "보스 노드")]
        [TestCase("nodes.Array.data[0].nextNodeIds.Array.data[0]", 9, "존재하지 않는")]
        [TestCase("nodes.Array.data[0].nextNodeIds.Array.data[0]", 2, "도달할 수 없")]
        [TestCase("nodes.Array.data[1].nextNodeIds.Array.data[0]", 1, "자기 자신")]
        [TestCase("nodes.Array.data[1].nextNodeIds.Array.data[0]", 0, "순환")]
        [TestCase("nodes.Array.data[1].nextNodeIds.Array.size", 0, "끊겼습니다")]
        [TestCase("nodes.Array.data[2].nextNodeIds.Array.size", 1, "보스 노드")]
        [TestCase("nodes.Array.data[1].nodeType", (int)NodeType.Battle, "몬스터 조합")]
        [TestCase("nodes.Array.data[1].nodeType", (int)NodeType.Elite, "몬스터 조합")]
        public void RejectsInvalidConfiguration(string field, int value, string expected)
        {
            var stage = ScriptableObject.CreateInstance<StageData>();
            var encounter = ScriptableObject.CreateInstance<EnemyEncounterData>();
            try
            {
                // 원본 에셋과 독립적인 시작 → 휴식 → 보스 경로를 만든다.
                using var serialized = new SerializedObject(stage);
                var nodes = serialized.FindProperty("nodes");
                nodes.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    var node = nodes.GetArrayElementAtIndex(i);
                    node.FindPropertyRelative("nodeId").intValue = i;
                    var type = i == 0 ? NodeType.Start : i == 1 ? NodeType.Rest : NodeType.Boss;
                    node.FindPropertyRelative("nodeType").intValue = (int)type;
                    if (type == NodeType.Boss)
                    {
                        node.FindPropertyRelative("encounter").objectReferenceValue = encounter;
                        continue;
                    }

                    var links = node.FindPropertyRelative("nextNodeIds");
                    links.arraySize = 1;
                    links.GetArrayElementAtIndex(0).intValue = i + 1;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsNull(stage.GetValidationError());

                serialized.FindProperty(field).intValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                StringAssert.Contains(expected, stage.GetValidationError());
            }
            finally
            {
                Object.DestroyImmediate(stage);
                Object.DestroyImmediate(encounter);
            }
        }
    }
}
