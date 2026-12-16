using TMPro;
using UnityEngine;

public class CombatHealthView : MonoBehaviour
{
    private TextMeshPro label;
    private bool hasValue;
    private int shownHp;
    private int shownMaxHp;
    private int shownBlock;

    public void Initialize(TMP_FontAsset font)
    {
        if (label != null)
            return;

        label = new GameObject("HP Text").AddComponent<TextMeshPro>();
        label.transform.SetParent(transform, false);
        SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>();

        if (sprite != null)
        {
            Bounds bounds = sprite.bounds;
            label.transform.position = new Vector3(bounds.center.x, bounds.min.y - 0.25f, bounds.center.z);
            label.sortingLayerID = sprite.sortingLayerID;
            label.sortingOrder = sprite.sortingOrder + 1;
        }
        else
        {
            label.transform.localPosition = Vector3.down;
        }

        if (font != null)
            label.font = font;

        label.fontSize = 4f;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(4f, 0.6f);
    }

    public void ShowHealth(int hp, int maxHp, int block = 0)
    {
        if (label == null)
            return;

        bool isVisible = hp > 0;

        if (label.gameObject.activeSelf != isVisible)
            label.gameObject.SetActive(isVisible);

        if (!isVisible)
        {
            hasValue = false;
            return;
        }

        if (hasValue && shownHp == hp && shownMaxHp == maxHp && shownBlock == block)
            return;

        hasValue = true;
        shownHp = hp;
        shownMaxHp = maxHp;
        shownBlock = block;

        if (block > 0)
            label.SetText("체력 {0}/{1}({2})", hp, maxHp, block);
        else
            label.SetText("체력 {0}/{1}", hp, maxHp);
    }
}
