using NUnit.Framework;

public class HpTextTests
{
    [Test]
    public void 정상_범위는_그대로_표시()
    {
        Assert.AreEqual("HP 20 / 30", HpText.Format(20, 30));
    }

    [Test]
    public void 음수는_0으로_표시()
    {
        Assert.AreEqual("HP 0 / 30", HpText.Format(-5, 30));
    }

    [Test]
    public void 최대치를_넘으면_최대치로_표시()
    {
        Assert.AreEqual("HP 30 / 30", HpText.Format(35, 30));
    }
}
