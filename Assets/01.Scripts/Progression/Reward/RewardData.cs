using System.Collections.Generic;
using UnityEngine;

namespace OZGL.Progression
{
    [CreateAssetMenu(fileName = "RewardData", menuName = "OZGL/Reward Data")]
    public sealed class RewardData : ScriptableObject
    {
        [Header("확정 보상")]
        [SerializeField, Min(0)] private int gold;
        [SerializeField, Min(0)] private int experience;

        [Header("선택 보상")]
        [SerializeField, Tooltip("RunData에서 사용하는 아이템 ID 목록입니다. 비워 두면 확정 보상만 적용합니다.")]
        private List<string> itemIds = new();

        public int Gold => gold;
        public int Experience => experience;
        public IReadOnlyList<string> ItemIds => itemIds;

        public string GetValidationError()
        {
            if (gold < 0 || experience < 0)
                return "보상 골드와 경험치는 0 이상이어야 합니다.";

            var seen = new HashSet<string>();
            foreach (string id in itemIds)
            {
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                    return "보상 아이템 ID가 비어 있거나 앞뒤에 공백이 있습니다.";
                if (!seen.Add(id))
                    return $"보상 아이템 ID '{id}'가 중복됩니다.";
            }

            return null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (GetValidationError() is string error)
                Debug.LogWarning($"[{name}] {error}", this);
        }
#endif
    }
}
