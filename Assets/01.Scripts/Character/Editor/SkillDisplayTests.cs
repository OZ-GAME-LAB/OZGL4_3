using NUnit.Framework;
using UnityEngine;

public class SkillDisplayTests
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
    public void 눈금_0이면_아무_눈금_문구()
    {
        Assert.AreEqual("아무 눈금", SkillText.Condition(0));
    }

    [Test]
    public void 눈금_4이면_눈금_4_문구()
    {
        Assert.AreEqual("눈금 4", SkillText.Condition(4));
    }

    [Test]
    public void IsUsedThisTurn은_MarkUsed와_ResetForTurn에_따라_바뀜()
    {
        var slot = new SkillSlot(0, MakeSkill(0));
        Assert.IsFalse(slot.IsUsedThisTurn);

        slot.MarkUsed();
        Assert.IsTrue(slot.IsUsedThisTurn);

        slot.ResetForTurn();
        Assert.IsFalse(slot.IsUsedThisTurn);
    }
}
