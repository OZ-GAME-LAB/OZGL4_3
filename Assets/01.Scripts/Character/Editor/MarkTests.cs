using NUnit.Framework;

public class MarkTests
{
    [Test]
    public void 표식_없으면_2배_안됨()
    {
        Assert.AreEqual(5, MarkRules.CalcDamage(5, 0, false, true, 1f));
    }

    [Test]
    public void 표식_있고_옵션_켜지면_2배()
    {
        Assert.AreEqual(10, MarkRules.CalcDamage(5, 0, true, true, 1f));
    }

    [Test]
    public void 옵션_꺼져_있으면_표식과_무관()
    {
        Assert.AreEqual(5, MarkRules.CalcDamage(5, 0, true, false, 1f));
    }

    [Test]
    public void 버프가_먼저_더해지고_2배_후_받는_배율_적용()
    {
        // (5 + 3) * 2 = 16, 16 * 1.5 = 24
        Assert.AreEqual(24, MarkRules.CalcDamage(5, 3, true, true, 1.5f));
    }

    [Test]
    public void 표식_대상에게_피해를_줘도_지속_시간은_그대로()
    {
        var marks = new EnemyMarks();
        marks.Apply(1, 2);

        int damage = MarkRules.CalcDamage(5, 0, marks.IsMarked(1), true, 1f);
        Assert.AreEqual(10, damage);

        marks.TickEnemyTurn();
        Assert.IsTrue(marks.IsMarked(1), "적 턴 1회 후에도 표식이 남아야 합니다");
    }


    [Test]
    public void 재표식은_더_긴_지속_시간으로_갱신()
    {
        var marks = new EnemyMarks();
        marks.Apply(1, 1);
        marks.Apply(1, 3);

        marks.TickEnemyTurn();
        marks.TickEnemyTurn();
        Assert.IsTrue(marks.IsMarked(1));
    }

    [Test]
    public void Clear하면_표식_없음()
    {
        var marks = new EnemyMarks();
        marks.Apply(1, 2);
        marks.Clear();
        Assert.IsFalse(marks.IsMarked(1));
    }
}
