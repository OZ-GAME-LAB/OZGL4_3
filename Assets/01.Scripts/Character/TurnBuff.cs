using System;

public class TurnBuff
{
    public int AttackBonus { get; private set; }

    public void AddAttackBonus(int amount)
    {
        if (amount > 0) AttackBonus += amount;
    }

    // 기본 피해에 이번 턴 보너스를 더한 값 (배율 적용 전)
    public int ApplyToAttack(int baseDamage)
    {
        return Math.Max(0, baseDamage + AttackBonus);
    }

    public void Reset() => AttackBonus = 0;
}
