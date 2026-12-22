using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class RouteView : MonoBehaviour
    {
        [SerializeField] private Image connectionPrefab;
        [SerializeField] private NodeButton nodePrefab;

        internal static readonly Color32 Gold = new(255, 198, 107, 255);
        internal static readonly Color32 Jade = new(134, 210, 180, 255);
        internal static readonly Color32 Muted = new(179, 160, 142, 255);

        internal void DrawPreview(StageData stage) => Draw(stage, null, null);
        internal void DrawMap(RunData run, Action<int> enter) => Draw(run.Stage, run, enter);

        private void Draw(StageData stage, RunData run, Action<int> enter)
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            bool preview = run == null;
            Vector2 min = stage.Nodes[0].Position;
            Vector2 max = min;
            foreach (var node in stage.Nodes)
            {
                min = Vector2.Min(min, node.Position);
                max = Vector2.Max(max, node.Position);
            }

            // 미리보기는 왼쪽에서 오른쪽으로, 실제 맵은 아래에서 위로 진행한다.
            var size = ((RectTransform)transform).rect.size;
            var usable = preview ? new Vector2(size.y, size.x) - Vector2.one * 40
                : size - ((RectTransform)nodePrefab.transform).sizeDelta;
            var span = max - min;
            float scale = Mathf.Min(usable.x / Mathf.Max(span.x, 1), usable.y / Mathf.Max(span.y, 1));
            Vector2 Point(NodeData node)
            {
                var delta = (node.Position - (min + max) / 2) * scale;
                return preview ? new Vector2(delta.y, -delta.x) : delta;
            }

            foreach (var node in stage.Nodes)
            {
                foreach (int next in node.NextNodeIds)
                {
                    var from = Point(node);
                    var to = Point(stage.GetNode(next));
                    var line = Instantiate(connectionPrefab, transform);
                    line.rectTransform.anchoredPosition = (from + to) / 2;
                    line.rectTransform.sizeDelta = new Vector2((to - from).magnitude, preview ? 2 : 4);
                    line.rectTransform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.right, to - from));
                    if (preview || run.CurrentNodeId == node.NodeId)
                        line.color = Gold;
                    else if (run.ClearedNodeIds.Contains(node.NodeId) && run.ClearedNodeIds.Contains(next))
                        line.color = Jade;
                }
            }

            Button first = null;
            foreach (var node in stage.Nodes)
            {
                if (preview)
                {
                    var dot = Instantiate(connectionPrefab, transform);
                    dot.rectTransform.anchoredPosition = Point(node);
                    dot.rectTransform.sizeDelta = Vector2.one * (node.Type == NodeType.Boss ? 26 : 16);
                    dot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                    dot.color = node.Type == NodeType.Start ? Jade : Gold;
                    continue;
                }

                var view = Instantiate(nodePrefab, transform);
                ((RectTransform)view.transform).anchoredPosition = Point(node);
                var button = view.Bind(node, run, enter);
                if (button.interactable && first == null)
                    first = button;
            }

            if (first != null)
                first.Select();
        }
    }
}
