using NUnit.Framework;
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
            Assert.IsEmpty(next.Items);
        }
    }
}
