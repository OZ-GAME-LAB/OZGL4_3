using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class SkillSlotTests
{
    SkillData MakeSkill(int requiredFace)
    {
        var skill = ScriptableObject.CreateInstance<SkillData>();
        skill.skillName = "test";
        skill.requiredFace = requiredFace;
        skill.effect = new SkillEffect { type = SkillEffectType.Attack, value = 5 };
        return skill;
    }

    [Test]
    public void 조건_눈금이_맞으면_true()
    {
        var slot = new SkillSlot(0, MakeSkill(4));
        bool ok = slot.TryGetEffect(4, out var effect);
        Assert.IsTrue(ok);
        Assert.AreEqual(5, effect.value);
    }

    [Test]
    public void 조건_눈금이_틀리면_false()
    {
        var slot = new SkillSlot(0, MakeSkill(4));
        Assert.IsFalse(slot.TryGetEffect(3, out _));
    }

    [Test]
    public void requiredFace_0이면_아무_눈금이나_true()
    {
        var slot = new SkillSlot(0, MakeSkill(0));
        for (int face = 1; face <= 6; face++)
            Assert.IsTrue(slot.TryGetEffect(face, out _), $"face {face}");
    }

    [Test]
    public void MarkUsed_후_같은_턴에는_false()
    {
        var slot = new SkillSlot(0, MakeSkill(0));
        slot.MarkUsed();
        Assert.IsFalse(slot.TryGetEffect(1, out _));
    }

    [Test]
    public void ResetForTurn_후에는_다시_true()
    {
        var slot = new SkillSlot(0, MakeSkill(0));
        slot.MarkUsed();
        slot.ResetForTurn();
        Assert.IsTrue(slot.TryGetEffect(1, out _));
    }

    [Test]
    public void 빈_슬롯은_false()
    {
        var slot = new SkillSlot(0, null);
        Assert.IsFalse(slot.TryGetEffect(1, out _));
    }

    [Test]
    public void PartyMember_슬롯ID는_partyIndex곱하기4_플러스_인덱스()
    {
        var data = ScriptableObject.CreateInstance<CharacterData>();
        data.maxHp = 30;
        data.startingSkills = new List<SkillData> { MakeSkill(0), MakeSkill(0) };

        var member = new PartyMember(data, 1);
        Assert.AreEqual(30, member.CurrentHp);
        Assert.AreEqual(4, member.Slots[0].SlotId);
        Assert.AreEqual(7, member.Slots[3].SlotId);
        Assert.IsTrue(member.Slots[2].IsEmpty);
    }

    [Test]
    public void 조건부_스킬은_지정_눈금에서만_true()
    {
        var data = ScriptableObject.CreateInstance<CharacterData>();
        data.maxHp = 30;
        data.startingSkills = new List<SkillData> { MakeSkill(0), MakeSkill(0), MakeSkill(4) };

        var member = new PartyMember(data, 0);
        var strike = member.Slots[2];

        for (int face = 1; face <= 6; face++)
        {
            bool expected = face == 4;
            Assert.AreEqual(expected, strike.TryGetEffect(face, out _), $"face {face}");
        }
    }

    [Test]
    public void 파티원_턴_리셋_후_조건부_스킬이_다시_발동()
    {
        var data = ScriptableObject.CreateInstance<CharacterData>();
        data.maxHp = 30;
        data.startingSkills = new List<SkillData> { MakeSkill(0), MakeSkill(0), MakeSkill(4) };

        var member = new PartyMember(data, 0);
        var strike = member.Slots[2];

        strike.MarkUsed();
        Assert.IsFalse(strike.TryGetEffect(4, out _), "사용 직후에는 false여야 합니다");

        member.ResetAllSlots();
        Assert.IsTrue(strike.TryGetEffect(4, out _), "턴 리셋 후에는 true여야 합니다");
    }
}
