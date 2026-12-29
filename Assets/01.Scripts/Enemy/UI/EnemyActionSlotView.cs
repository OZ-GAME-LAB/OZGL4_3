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
        bool supportsCount = intent.type == EnemyActionType.Attack;

        if (supportsCount && intent.count > 1)
        {
            valueText.SetText(
                "{0}x{1}",
                intent.value,
                intent.count);
        }
        else
        {
            valueText.SetText("{0}", intent.value);
        }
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