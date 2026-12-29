using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OZGL.Progression.Tests
{
    public class BattleRewardTests
    {
        private StageData stage;
        private RewardData reward;
        private CharacterData character;
        private RunData run;

        [SetUp]
        public void SetUp()
        {
            stage = Object.Instantiate(AssetDatabase.LoadAssetAtPath<StageData>(
                "Assets/03.Data/Progression/Stage/Stage_01.asset"));
            reward = ScriptableObject.CreateInstance<RewardData>();
            character = ScriptableObject.CreateInstance<CharacterData>();
            character.maxHp = 30;
            run = RunManager.StartRun(character, character);
        }

        [TearDown]
        public void TearDown()
        {
            RunManager.EndRun();
            Object.DestroyImmediate(character);
            Object.DestroyImmediate(stage);
            Object.DestroyImmediate(reward);
        }

        private void SetReward(int nodeIndex, int gold, int experience, params string[] ids)
        {
            using var data = new SerializedObject(reward);
            data.FindProperty("gold").intValue = gold;
            data.FindProperty("experience").intValue = experience;
            var items = data.FindProperty("itemIds");
            items.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
                items.GetArrayElementAtIndex(i).stringValue = ids[i];
            data.ApplyModifiedPropertiesWithoutUndo();

            using var map = new SerializedObject(stage);
            map.FindProperty("nodes").GetArrayElementAtIndex(nodeIndex)
                .FindPropertyRelative("rewardOverride").objectReferenceValue = reward;
            map.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Win(int nodeId)
        {
            Assert.IsTrue(run.TryEnterBattle(nodeId));
            run.FinishBattle(global::BattleResult.Victory);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ChoiceLocksBothBranchesUntilClaimedOrSkipped(bool claim)
        {
            SetReward(1, 17, 8, "first", "second");
            run.BeginStage(stage);
            Win(1);
            run.FinishBattle(global::BattleResult.Victory);
            Assert.AreSame(reward, run.PendingReward);
            Assert.AreEqual(17, run.Gold);
            Assert.AreEqual(8, run.Experience);
            Assert.IsFalse(run.TryClaimReward("unknown"));
            Assert.IsEmpty(run.Items);
            Assert.IsFalse(run.CanEnterBattle(2));
            Assert.IsFalse(run.TryEnterBattle(3));
            Assert.Throws<System.InvalidOperationException>(() => run.EnterNode(2));
            Assert.Throws<System.InvalidOperationException>(() => run.BeginStage(stage));

            Assert.IsTrue(claim ? run.TryClaimReward("second") : run.TrySkipReward());
            Assert.IsNull(run.PendingReward);
            Assert.IsFalse(run.TryClaimReward("first"));
            Assert.IsFalse(run.TrySkipReward());
            run.FinishBattle(global::BattleResult.Victory);
            Assert.AreEqual(17, run.Gold);
            Assert.AreEqual(8, run.Experience);
            Assert.AreEqual(claim ? 1 : 0, run.Items.Count);
            if (claim)
                Assert.AreEqual(1, run.Items["second"]);
            Assert.IsTrue(run.CanEnterBattle(2));
            Assert.IsTrue(run.TryEnterBattle(3));
        }

        [Test]
        public void RewardSummaryUsesActualGainsAndClearsOnNextBattle()
        {
            SetReward(1, 30, 10);
            run.BeginStage(stage);
            run.AddGold(int.MaxValue - 5);
            Win(1);
            Assert.AreEqual((5, 10), run.LastBattleGains);
            Assert.AreEqual(int.MaxValue, run.Gold);
            Assert.IsTrue(run.TryEnterBattle(2));
            Assert.AreEqual((0, 0), run.LastBattleGains);
            run.FinishBattle(global::BattleResult.Defeat);
            Assert.AreEqual((0, 0), run.LastBattleGains);
        }

        [Test]
        public void BossChoiceRemainsAvailableAfterVictory()
        {
            SetReward(5, 0, 0, "boss");
            run.BeginStage(stage);
            foreach (int nodeId in new[] { 1, 2, 4 })
            {
                Win(nodeId);
                Assert.IsTrue(run.TrySkipReward());
            }
            int before = run.Gold;
            Win(5);
            Assert.AreEqual(global::BattleResult.Victory, run.StageResult);
            Assert.AreEqual(before, run.Gold);
            Assert.IsTrue(run.TryClaimReward("boss"));
            Assert.IsFalse(run.TryClaimReward("boss"));
            Assert.AreEqual(1, run.Items["boss"]);
        }

        [Test]
        public void EmptyRewardAllowsProgressWithoutClaim()
        {
            SetReward(1, 0, 0);
            run.BeginStage(stage);
            Win(1);
            Assert.AreEqual(0, run.Gold);
            Assert.AreEqual(0, run.Experience);
            Assert.IsNull(run.PendingReward);
            Assert.IsTrue(run.TryEnterBattle(2));
        }

        [Test]
        public void DefeatPreservesEarlierRewardsAndDoesNotOfferItems()
        {
            SetReward(2, 50, 20, "second");
            run.BeginStage(stage);
            Win(1);
            Assert.IsTrue(run.TrySkipReward());
            Assert.IsTrue(run.TryEnterBattle(2));
            run.FinishBattle(global::BattleResult.Defeat);
            Assert.AreEqual(stage.GetReward(1).Gold, run.Gold);
            Assert.AreEqual(stage.GetReward(1).Experience, run.Experience);
            Assert.IsNull(run.PendingReward);
            Assert.IsFalse(run.TryClaimReward("second"));
        }

        [Test]
        public void InvalidItemCannotBlockTheRunAfterVictory()
        {
            SetReward(1, 10, 0, " ");
            StringAssert.Contains("아이템 ID", stage.GetLaunchError());
        }
    }
}
