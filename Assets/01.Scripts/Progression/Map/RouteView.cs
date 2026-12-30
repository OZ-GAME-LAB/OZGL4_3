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

        private void Prepare(StageData stage, out Vector2 min, out Vector2 max)
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            min = max = stage.Nodes[0].Position;
            foreach (var node in stage.Nodes)
            {
                min = Vector2.Min(min, node.Position);
                max = Vector2.Max(max, node.Position);
            }
        }

        // 스테이지 선택 화면의 미리보기는 왼쪽에서 오른쪽으로 진행한다.
        internal void DrawPreview(StageData stage)
        {
            Prepare(stage, out var min, out var max);
            var size = ((RectTransform)transform).rect.size;
            var usable = new Vector2(size.y, size.x) - Vector2.one * 40;
            var span = max - min;
            float scale = Mathf.Min(usable.x / Mathf.Max(span.x, 1), usable.y / Mathf.Max(span.y, 1));
            Vector2 Point(NodeData node)
            {
                var delta = (node.Position - (min + max) / 2) * scale;
                return new Vector2(delta.y, -delta.x);
            }

            foreach (var node in stage.Nodes)
            {
                foreach (int next in node.NextNodeIds)
                {
                    var from = Point(node);
                    var to = Point(stage.GetNode(next));
                    var line = Instantiate(connectionPrefab, transform);
                    line.rectTransform.anchoredPosition = (from + to) / 2;
                    line.rectTransform.sizeDelta = new Vector2((to - from).magnitude, 2);
                    line.rectTransform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.right, to - from));
                    line.color = Gold;
                }
            }

            foreach (var node in stage.Nodes)
            {
                var dot = Instantiate(connectionPrefab, transform);
                dot.rectTransform.anchoredPosition = Point(node);
                dot.rectTransform.sizeDelta = Vector2.one * (node.Type == NodeType.Boss ? 26 : 16);
                dot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                dot.color = node.Type == NodeType.Start ? Jade : Gold;
            }
        }

        // 노드와 경로는 양피지에 대한 상대 좌표로 배치해 창 크기가 바뀌어도 함께 움직인다.
        internal float DrawMap(RunData run, Action<int> enter)
        {
            var stage = run.Stage;
            Prepare(stage, out var min, out var max);
            var area = (RectTransform)transform;
            Vector2 Point(NodeData node) => new(
                max.x == min.x ? 0.5f : Mathf.InverseLerp(min.x, max.x, node.Position.x),
                max.y == min.y ? 0.5f : Mathf.InverseLerp(min.y, max.y, node.Position.y));

            foreach (var node in stage.Nodes)
            {
                foreach (int next in node.NextNodeIds)
                {
                    Color32 ink = new(97, 68, 48, 160);
                    if (run.CurrentNodeId == node.NodeId)
                        ink = new Color32(157, 46, 26, 255);
                    else if (run.ClearedNodeIds.Contains(node.NodeId) && run.ClearedNodeIds.Contains(next))
                        ink = new Color32(48, 93, 73, 255);
                    DrawPath(Point(node), Point(stage.GetNode(next)), ink);
                }
            }

            Button first = null;
            float current = 0, target = 0;
            foreach (var node in stage.Nodes)
            {
                var view = Instantiate(nodePrefab, transform);
                var point = Point(node);
                Place((RectTransform)view.transform, point);
                var button = view.Bind(node, run, enter);
                if (run.CurrentNodeId == node.NodeId)
                    current = point.y;
                if (button.interactable && first == null)
                {
                    first = button;
                    target = point.y;
                }
            }

            if (first != null)
                first.Select();
            float focus = first == null ? current : (current + target) * 0.5f;
            return Mathf.Lerp(area.anchorMin.y, area.anchorMax.y, focus);
        }

        private void DrawPath(Vector2 from, Vector2 to, Color32 ink)
        {
            var length = Vector2.Scale(to - from, ((RectTransform)transform).rect.size).magnitude;
            int steps = Mathf.Max(2, Mathf.RoundToInt(length / 17f));
            for (int i = 1; i < steps; i++)
            {
                float t = (float)i / steps;
                var dot = Instantiate(connectionPrefab, transform);
                Place(dot.rectTransform, new Vector2(Mathf.SmoothStep(from.x, to.x, t), Mathf.Lerp(from.y, to.y, t)));
                dot.rectTransform.sizeDelta = Vector2.one * 5;
                dot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                dot.color = ink;
            }
        }

        private static void Place(RectTransform rect, Vector2 point)
        {
            rect.anchorMin = rect.anchorMax = point;
            rect.anchoredPosition = Vector2.zero;
        }
    }
}
