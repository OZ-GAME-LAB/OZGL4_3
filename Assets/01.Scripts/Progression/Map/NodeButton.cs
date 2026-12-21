using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class NodeButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image accent;
        [SerializeField] private TMP_Text title;

        internal Button Bind(NodeData node, RunData run, Action<int> enter)
        {
            int id = node.NodeId;
            gameObject.name = $"Node_{id}";
            bool current = run.CurrentNodeId == id;
            bool cleared = run.ClearedNodeIds.Contains(id);
            bool available = run.CanEnterBattle(id);
            title.text = node.Type switch
            {
                NodeType.Start => "시작",
                NodeType.Boss => "보스",
                NodeType.Elite => "엘리트",
                _ => "전투"
            };

            accent.color = available ? RouteView.Gold : cleared ? RouteView.Jade : RouteView.Muted;
            if (cleared && !current)
                accent.color = Color.Lerp(Color.black, RouteView.Jade, 0.55f);
            if (!available && !cleared)
                title.color = RouteView.Muted;

            button.interactable = available;
            if (available)
                button.onClick.AddListener(() => enter(id));
            return button;
        }
    }
}
