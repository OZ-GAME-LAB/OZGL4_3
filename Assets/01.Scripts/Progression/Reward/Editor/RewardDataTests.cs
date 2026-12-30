using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OZGL.Progression.Tests
{
    public class RewardDataTests
    {
        [Test]
        public void StageResolvesBattleRewardsAndNodeOverrides()
        {
            var original = AssetDatabase.LoadAssetAtPath<StageData>(
                "Assets/03.Data/Progression/Stage/Stage_01.asset");
            var stage = Object.Instantiate(original);
            var custom = ScriptableObject.CreateInstance<RewardData>();
            try
            {
                Assert.IsNull(stage.GetLaunchError());
                Assert.IsNull(stage.GetReward(-1));
                Assert.IsNull(stage.GetReward(stage.StartNodeId));

                using var serialized = new SerializedObject(stage);
                var node = serialized.FindProperty("nodes").GetArrayElementAtIndex(1);
                int id = node.FindPropertyRelative("nodeId").intValue;
                var battle = stage.GetReward(id);
                var boss = stage.GetReward(5);
                node.FindPropertyRelative("nodeType").intValue = (int)NodeType.Elite;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var elite = stage.GetReward(id);

                foreach (var reward in new[] { battle, elite, boss })
                {
                    Assert.IsNotNull(reward);
                    Assert.IsNull(reward.GetValidationError());
                }
                CollectionAssert.AllItemsAreUnique(new[] { battle, elite, boss });

                var rewardOverride = node.FindPropertyRelative("rewardOverride");
                rewardOverride.objectReferenceValue = custom;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreSame(custom, stage.GetReward(id));
                Assert.AreSame(battle, original.GetReward(id));

                rewardOverride.objectReferenceValue = null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreSame(elite, stage.GetReward(id));
            }
            finally
            {
                Object.DestroyImmediate(stage);
                Object.DestroyImmediate(custom);
            }
        }

        [TestCase(null, true)]
        [TestCase("second", true)]
        [TestCase(" ", false)]
        [TestCase(" second", false)]
        [TestCase("first", false)]
        public void ValidatesOptionalItemCandidates(string secondId, bool valid)
        {
            var reward = ScriptableObject.CreateInstance<RewardData>();
            try
            {
                using var serialized = new SerializedObject(reward);
                serialized.FindProperty("gold").intValue = 30;
                serialized.FindProperty("experience").intValue = 10;
                if (secondId != null)
                {
                    var ids = serialized.FindProperty("itemIds");
                    ids.arraySize = 2;
                    ids.GetArrayElementAtIndex(0).stringValue = "first";
                    ids.GetArrayElementAtIndex(1).stringValue = secondId;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreEqual(30, reward.Gold);
                Assert.AreEqual(10, reward.Experience);
                Assert.AreEqual(secondId == null ? 0 : 2, reward.ItemIds.Count);
                Assert.AreEqual(valid, reward.GetValidationError() == null);
            }
            finally
            {
                Object.DestroyImmediate(reward);
            }
        }
    }
}
