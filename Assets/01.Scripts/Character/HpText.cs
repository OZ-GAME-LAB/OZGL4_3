using UnityEngine;

public static class HpText
{
    public static string Format(int current, int max)
    {
        int shown = Mathf.Clamp(current, 0, max);
        return $"HP {shown} / {max}";
    }
}
