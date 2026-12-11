using TMPro;
using UnityEngine;

public class CombatHealthView : MonoBehaviour
{
    private TextMeshPro label;
    private EnemyController enemy;
    private bool hasValue;
    private float shownHp;
    private float shownMaxHp;
    private float shownBlock;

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
            label.transform.position = new Vector3(
                bounds.center.x, bounds.min.y - 0.25f, bounds.center.z);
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

    public void TrackEnemy(EnemyController source)
    {
        enemy = source;
        RefreshEnemy();
    }

    private void LateUpdate()
    {
        RefreshEnemy();
    }

    private void RefreshEnemy()
    {
        if (enemy != null)
            ShowHealth(enemy.NowHp, enemy.MaxHp, enemy.EnemyBlock);
    }

    public void ShowHealth(float hp, float maxHp, float block = 0f)
    {
        if (label == null || (hasValue && shownHp == hp &&
            shownMaxHp == maxHp && shownBlock == block))
            return;

        hasValue = true;
        shownHp = hp;
        shownMaxHp = maxHp;
        shownBlock = block;
        string blockText = block > 0f ? $" ({block:0.##})" : "";
        label.text = $"체력 {hp:0.##} / {maxHp:0.##}{blockText}";
    }
}
