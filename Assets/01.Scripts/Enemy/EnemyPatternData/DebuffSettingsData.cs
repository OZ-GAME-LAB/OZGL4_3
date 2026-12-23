using UnityEngine;

[CreateAssetMenu(menuName = "Data/Enemy/Debuff Settings")]
public class DebuffSettingsData : ScriptableObject
{
    [Header("취약")]
    [Tooltip("%로 적용됨")]
    [Min(0f)]
    public float vulnerableDamageIncreasePercent = 25f;

    [Header("약화")]
    [Tooltip("%로 적용됨")]
    [Min(0f)]
    public float weakDamageDecreasePercent = 50f;
}
