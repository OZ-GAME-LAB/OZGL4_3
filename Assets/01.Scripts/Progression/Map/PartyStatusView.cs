using TMPro;
using UnityEngine;

namespace OZGL.Progression
{
    public sealed class PartyStatusView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI memberName;
        [SerializeField] private TextMeshProUGUI health;
        [SerializeField] private RectTransform healthFill;

        internal void Show(RunPartyMember member)
        {
            int hp = member.CurrentHp;
            int maxHp = member.Data.maxHp;
            bool dead = hp == 0;

            memberName.text = member.DisplayName;
            memberName.color = dead ? RouteView.Muted : new Color32(255, 239, 217, 255);
            health.text = dead ? $"사망  0 / {maxHp}" : $"HP  {hp} / {maxHp}";
            health.color = dead ? new Color32(251, 156, 133, 255) : RouteView.Jade;
            healthFill.anchorMax = new Vector2(Mathf.Clamp01((float)hp / maxHp), 1f);
        }
    }
}
