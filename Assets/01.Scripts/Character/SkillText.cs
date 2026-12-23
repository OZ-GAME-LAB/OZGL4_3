public static class SkillText
{
    public const string AnyFace = "아무 눈금";
    public const string Empty = "비어 있음";

    public static string Condition(int requiredFace)
    {
        return requiredFace == 0 ? AnyFace : $"눈금 {requiredFace}";
    }
    public static string Effect(SkillEffect effect)
    {
        if (effect == null) return "";
        switch (effect.type)
        {
            case SkillEffectType.Attack: return $"피해 {effect.value}";
            case SkillEffectType.Defense: return $"방어 {effect.value}";
            case SkillEffectType.Heal: return $"회복 {effect.value}";
            case SkillEffectType.AttackBoost: return $"이번 턴 공격 +{effect.value}";
            default: return "";
        }
    }
}
