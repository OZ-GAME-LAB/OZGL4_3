using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyActionSlotView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI valueText;

    public bool IsConfigured => icon != null && valueText != null;

    public void Show(EnemyIntent intent, Sprite sprite)
    {
        icon.sprite = sprite;

        if (intent.type == EnemyActionType.Stunned)
            valueText.SetText(string.Empty);
        else
            ShowValue(intent);

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    private void ShowValue(EnemyIntent intent)
    {
        bool isAttack = intent.type == EnemyActionType.Attack;
        bool hasRange = isAttack && intent.displayMaxValue > intent.value;
        bool hasMultipleHits = isAttack && intent.count > 1;

        if (hasRange)
            valueText.SetText(hasMultipleHits ? "({0}~{1})x{2}" : "{0}~{1}", intent.value, intent.displayMaxValue, intent.count);
        else if (hasMultipleHits)
            valueText.SetText("{0}x{1}", intent.value, intent.count);
        else
            valueText.SetText("{0}", intent.value);
    }

    public void Clear()
    {
        if (icon != null)
            icon.sprite = null;

        if (valueText != null)
            valueText.SetText(string.Empty);

        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }
}