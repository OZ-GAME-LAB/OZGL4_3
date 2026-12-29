using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OZGL.Progression.Tests
{
    public class RunDataTests
    {
        private CharacterData character;

        [SetUp]
        public void SetUp()
        {
            character = ScriptableObject.CreateInstance<CharacterData>();
            character.maxHp = 30;
        }

        [TearDown]
        public void TearDown()
        {
            RunManager.EndRun();
            Object.DestroyImmediate(character);
        }

        [Test]
        public void PartyMembersKeepIndependentHealth()
        {
            var run = RunManager.StartRun(character, character);
            run.PartyMembers[0].SetCurrentHp(-1);
            Assert.AreEqual(0, run.PartyMembers[0].CurrentHp);
            Assert.AreEqual(30, run.PartyMembers[1].CurrentHp);
            run.PartyMembers[0].SetCurrentHp(50);
            Assert.AreEqual(30, run.PartyMembers[0].CurrentHp);
            Assert.AreEqual(30, character.maxHp);
        }

        [Test]
        public void ChangingStageOnlyResetsMapProgress()
        {
            var run = RunManager.StartRun(character);
            run.PartyMembers[0].SetCurrentHp(12);
            run.AddGold(10);
            run.AddItem("reroll");
            Assert.IsFalse(run.TryClearCurrentNode());
            run.EnterNode(0);
            Assert.IsTrue(run.TryClearCurrentNode());
            run.EnterStage(1);
            Assert.IsFalse(run.TryClearCurrentNode());

            run.EnterStage(2);
            Assert.IsNull(run.CurrentNodeId);
            Assert.IsEmpty(run.ClearedNodeIds);
            Assert.AreEqual(12, run.PartyMembers[0].CurrentHp);
            Assert.AreEqual(10, run.Gold);
            Assert.AreEqual(1, run.Items["reroll"]);
        }

        [Test]
        public void InvalidCostsDoNotChangeBalances()
        {
            var run = RunManager.StartRun(character);
            run.AddGold(5);
            run.AddItem("reroll", 2);
            Assert.IsFalse(run.TrySpendGold(-1));
            Assert.IsFalse(run.TrySpendGold(6));
            Assert.IsFalse(run.TryRemoveItem("reroll", 3));
            Assert.AreEqual(5, run.Gold);
            Assert.AreEqual(2, run.Items["reroll"]);
            Assert.IsTrue(run.TrySpendGold(5));
            Assert.IsTrue(run.TryRemoveItem("reroll", 2));
            Assert.IsEmpty(run.Items);
        }

        [Test]
        public void StageBranchesRequireAWinAndCannotBeRevisited()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageData>(
                "Assets/03.Data/Progression/Stage/Stage_01.asset");
            var run = RunManager.StartRun(character);
            run.BeginStage(stage);
            run.AddGold(35);
            run.AddItem("reroll");

            CollectionAssert.AreEqual(new[] { 0 }, run.ClearedNodeIds);
            Assert.IsFalse(run.TryEnterBattle(5));
            Assert.IsTrue(run.TryEnterBattle(1));
            Assert.IsFalse(run.TryEnterBattle(2));
            run.FinishBattle(global::BattleResult.Victory);
            Assert.IsTrue(run.TryClaimReward("Test_Item_01"));
            Assert.IsTrue(run.CanEnterBattle(2));
            Assert.IsTrue(run.CanEnterBattle(3));
            Assert.IsFalse(run.TryEnterBattle(1));
            Assert.IsTrue(run.TryEnterBattle(3));
            run.FinishBattle(global::BattleResult.Victory);
            Assert.IsTrue(run.TryClaimReward("Test_Item_02"));
            Assert.IsFalse(run.TryEnterBattle(2));
            Assert.IsTrue(run.TryEnterBattle(4));
            run.FinishBattle(global::BattleResult.Victory);
            Assert.IsTrue(run.TryClaimReward("Test_Item_03"));
            Assert.IsNull(run.StageResult);
            Assert.IsTrue(run.TryEnterBattle(5));
            run.FinishBattle(global::BattleResult.Victory);
            Assert.IsTrue(run.TrySkipReward());
            Assert.AreEqual(global::BattleResult.Victory, run.StageResult);
            CollectionAssert.AreEqual(new[] { 0, 1, 3, 4, 5 }, run.ClearedNodeIds);
            int gold = 35;
            int experience = 0;
            foreach (int id in new[] { 1, 3, 4, 5 })
            {
                gold += stage.GetReward(id).Gold;
                experience += stage.GetReward(id).Experience;
            }
            Assert.AreEqual(gold, run.Gold);
            Assert.AreEqual(experience, run.Experience);
            Assert.IsNull(run.PendingReward);
            Assert.AreEqual(1, run.Items["reroll"]);
            Assert.AreEqual(1, run.Items["Test_Item_01"]);
            Assert.AreEqual(1, run.Items["Test_Item_02"]);
            Assert.AreEqual(1, run.Items["Test_Item_03"]);
        }

        [Test]
        public void DefeatEndsStageWithoutClearingTheNode()
        {
            var run = RunManager.StartRun(character);
            run.BeginStage(AssetDatabase.LoadAssetAtPath<StageData>(
                "Assets/03.Data/Progression/Stage/Stage_01.asset"));
            Assert.IsTrue(run.TryEnterBattle(1));
            run.FinishBattle(global::BattleResult.Defeat);
            run.FinishBattle(global::BattleResult.Victory);
            Assert.AreEqual(global::BattleResult.Defeat, run.StageResult);
            Assert.AreEqual(0, run.Gold);
            Assert.AreEqual(0, run.Experience);
            Assert.IsNull(run.PendingReward);
            CollectionAssert.AreEqual(new[] { 0 }, run.ClearedNodeIds);
            Assert.IsFalse(run.TryEnterBattle(2));
        }

        [Test]
        public void NextRunStartsFresh()
        {
            var run = RunManager.StartRun(character);
            run.AddGold(10);
            run.AddItem("reroll");
            run.PartyMembers[0].SetCurrentHp(0);
            run.EnterStage(2);
            RunManager.EndRun();
            Assert.IsNull(RunManager.Current);

            var next = RunManager.StartRun(character);
            Assert.AreEqual(1, next.CurrentStage);
            Assert.AreEqual(30, next.PartyMembers[0].CurrentHp);
            Assert.AreEqual(0, next.Gold);
            Assert.AreEqual(0, next.Experience);
            Assert.IsNull(next.PendingReward);
            Assert.IsEmpty(next.Items);
        }
    }
}
