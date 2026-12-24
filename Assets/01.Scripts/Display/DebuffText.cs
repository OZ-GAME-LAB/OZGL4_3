using System.Collections.Generic;

public static class DebuffText
{
    private static readonly Dictionary<DebuffType, string> names = new()
    {
        { DebuffType.Vulnerable, "취약" },
        { DebuffType.Weak, "약화" },
        { DebuffType.Poison, "중독" }
    };

    public static string GetName(DebuffType type)
    {
        return names.TryGetValue(type, out string name) ? name : "미등록 디버프";
    }
}
