using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public abstract class UIPanel : MonoBehaviour
{
    public UIManager Manager { get; private set; }
    public UnityEngine.Object Owner { get; private set; }

    public bool IsRented { get; private set; }
    public bool IsFollowing { get; private set; }

    public Transform FollowTarget { get; private set; }
    public RectTransform ParentRect => parentRect;

    private RectTransform rect;
    private RectTransform parentRect;

    private bool hasContent;
    private bool isInView = true;

    internal void Initialize(UIManager manager)
    {
        Manager = manager;

        rect = GetComponent<RectTransform>();
        parentRect = rect.parent as RectTransform;

        OnInitialize();
        Release();
    }

    protected virtual void OnInitialize()
    {
    }

    internal void Rent(UnityEngine.Object owner)
    {
        Owner = owner;
        IsRented = true;

        FollowTarget = null;
        IsFollowing = false;
        isInView = true;

        SetContentVisible(false);
    }

    public void Follow(Transform target)
    {
        FollowTarget = target;
        IsFollowing = true;
        isInView = false;

        // 화면 위치를 부모의 중심 기준으로 적용한다.
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        RefreshVisibility();
    }

    internal void SetFollowPosition(
        Vector2 localPosition,
        bool visible)
    {
        if (visible)
            rect.anchoredPosition = localPosition;

        isInView = visible;
        RefreshVisibility();
    }

    protected void SetContentVisible(bool visible)
    {
        hasContent = visible;
        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        bool visible =
            IsRented &&
            hasContent &&
            isInView;

        if (gameObject.activeSelf != visible)
            gameObject.SetActive(visible);
    }

    public void Clear()
    {
        ClearContent();
        SetContentVisible(false);
    }

    internal void Release()
    {
        Clear();

        Owner = null;
        IsRented = false;

        FollowTarget = null;
        IsFollowing = false;
        isInView = true;
    }

    protected abstract void ClearContent();
}