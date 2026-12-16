public static class SkillText
{
    public const string AnyFace = "아무 눈금";
    public const string Empty = "비어 있음";

    public static string Condition(int requiredFace)
    {
        return requiredFace == 0 ? AnyFace : $"눈금 {requiredFace}";
    }
}
