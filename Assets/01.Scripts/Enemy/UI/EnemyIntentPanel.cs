using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class EnemyIntentPanel : MonoBehaviour
{
    [SerializeField] private List<EnemyIconEntry> icons = new();
    [SerializeField] private List<EnemyActionSlotView> slots = new();

    private readonly List<Sprite> resolvedIcons = new(3);

    private RectTransform rect;
    private RectTransform parentRect;

    private bool hasContent;
    private bool isInFront;

    public Transform Target { get; private set; }
    public bool IsInUse { get; private set; }

    public void Initialize()
    {
        rect = GetComponent<RectTransform>();
        parentRect = rect.parent as RectTransform;

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0f);

        if (resolvedIcons.Capacity < slots.Count)
            resolvedIcons.Capacity = slots.Count;

        Release();
    }

    public void Bind(Transform target)
    {
        Target = target;
        IsInUse = true;

        hasContent = false;
        isInFront = false;

        RefreshVisibility();
    }

    public bool TryShow(List<EnemyIntent> intents)
    {
        if (!IsInUse || Target == null || intents == null)
            return false;

        if (intents.Count == 0)
        {
            Clear();
            return true;
        }

        if (intents.Count > slots.Count)
            return false;

        resolvedIcons.Clear();

        for (int i = 0; i < intents.Count; i++)
        {
            EnemyActionSlotView slot = slots[i];

            if (slot == null || !slot.IsConfigured)
                return false;

            Sprite sprite = GetIcon(intents[i]);

            if (sprite == null)
                return false;

            resolvedIcons.Add(sprite);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            EnemyActionSlotView slot = slots[i];

            if (slot == null)
                continue;

            if (i < intents.Count)
                slot.Show(intents[i], resolvedIcons[i]);
            else
                slot.Clear();
        }

        hasContent = true;
        RefreshVisibility();

        return true;
    }

    private Sprite GetIcon(EnemyIntent intent)
    {
        for (int i = 0; i < icons.Count; i++)
        {
            EnemyIconEntry entry = icons[i];

            if (entry.ActionType != intent.type)
                continue;

            if (intent.type == EnemyActionType.Debuff &&
                entry.DebuffType != intent.debuffType)
                continue;

            if (intent.type == EnemyActionType.Attack || intent.type == EnemyActionType.Debuff)
            {
                switch (intent.targetType)
                {
                    case EnemyTargetType.Front:
                        return entry.FrontSprite != null
                            ? entry.FrontSprite : entry.Sprite;

                    case EnemyTargetType.Rear:
                        return entry.RearSprite != null
                            ? entry.RearSprite : entry.Sprite;

                    case EnemyTargetType.All:
                        return entry.AllSprite != null
                            ? entry.AllSprite : entry.Sprite;
                }
            }

            return entry.Sprite;
        }

        return null;
    }

    public void RefreshPosition(Camera camera)
    {
        if (Target == null || parentRect == null)
        {
            isInFront = false;
            RefreshVisibility();
            return;
        }

        Vector3 screenPosition =
            camera.WorldToScreenPoint(Target.position);

        isInFront = screenPosition.z > 0f;

        if (isInFront)
        {
            bool converted =
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentRect,
                    screenPosition,
                    null,
                    out Vector2 localPosition);

            isInFront = converted;

            if (converted)
                rect.anchoredPosition = localPosition;
        }

        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        bool visible =
            IsInUse &&
            hasContent &&
            isInFront;

        if (gameObject.activeSelf != visible)
            gameObject.SetActive(visible);
    }

    public void Clear()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null)
                slots[i].Clear();
        }

        resolvedIcons.Clear();
        hasContent = false;

        RefreshVisibility();
    }

    public void Release()
    {
        Clear();

        Target = null;
        IsInUse = false;
        isInFront = false;

        RefreshVisibility();
    }
}