using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    [RequireComponent(typeof(Button))]
    public sealed class RewardButton : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;

        private Action<string> onClaim;
        private string itemId;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => onClaim(itemId));
        }

        internal void Bind(string id, Action<string> claim)
        {
            itemId = id;
            onClaim = claim;
            label.text = id;
        }
    }
}
