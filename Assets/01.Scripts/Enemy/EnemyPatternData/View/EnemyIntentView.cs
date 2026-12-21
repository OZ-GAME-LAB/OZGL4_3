using TMPro;
using UnityEngine;

public class EnemyIntentView : MonoBehaviour
{
    [SerializeField] private TextMeshPro label;

    private bool hasValue;
    private EnemyIntent shownIntent;

    public void Show(EnemyIntent intent)
    {
        if (label == null)
            return;

        bool sameAction = shownIntent.type == intent.type && shownIntent.targetId == intent.targetId;
        bool sameValue = shownIntent.value == intent.value && shownIntent.count == intent.count;

        if (hasValue && sameAction && sameValue)
            return;

        hasValue = true;
        shownIntent = intent;

        switch (intent.type)
        {
            case EnemyActionType.Attack:
                if (intent.count <= 1)
                    label.SetText("대상 {0}: 피해 {1}", intent.targetId, intent.value);
                else
                    label.SetText("대상 {0}: 피해{1}x{2}", intent.targetId, intent.value, intent.count);
                break;

            case EnemyActionType.Defend:
                label.SetText("방어도 {0}", intent.value);
                break;

            case EnemyActionType.Buff:
                label.SetText("공격력 증가 {0}", intent.value);
                break;

            case EnemyActionType.Stunned:
                label.SetText("기절");
                break;

            default:
                Clear();
                break;
        }
    }

    public void Clear()
    {
        if (label != null)
            label.SetText(string.Empty);

        hasValue = false;
    }
}
