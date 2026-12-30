using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class NodeButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image accent;
        [SerializeField, Tooltip("NodeType 순서로 지정")] private Sprite[] badges;
        [SerializeField] private GameObject highlight;
        [SerializeField] private GameObject marker;
        [SerializeField] private GameObject check;

        internal Button Bind(NodeData node, RunData run, Action<int> enter)
        {
            int id = node.NodeId;
            gameObject.name = $"Node_{id}";
            bool current = run.CurrentNodeId == id;
            bool cleared = run.ClearedNodeIds.Contains(id);
            bool available = run.CanEnterBattle(id);

            accent.sprite = badges[(int)node.Type];
            accent.color = available || current ? Color.white :
                cleared ? new Color32(162, 201, 155, 255) : new Color32(190, 161, 128, 255);
            highlight.SetActive(available);
            marker.SetActive(current);
            check.SetActive(cleared && !current);
            button.interactable = available;
            if (available)
                button.onClick.AddListener(() => enter(id));
            return button;
        }
    }
}
