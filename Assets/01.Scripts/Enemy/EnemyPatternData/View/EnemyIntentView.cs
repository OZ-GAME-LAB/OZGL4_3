using System.Text;
using TMPro;
using UnityEngine;

public class EnemyIntentView : MonoBehaviour
{
    [SerializeField] private TextMeshPro label;

    private bool hasValue;
    private EnemyIntent shownIntent;

    private readonly StringBuilder intentBuilder = new(64);

    public void Show(EnemyIntent intent)
    {
        if (label == null)
            return;

        bool sameAction = shownIntent.type == intent.type && shownIntent.targetId == intent.targetId && shownIntent.targetType == intent.targetType;
        bool sameValue = shownIntent.value == intent.value && shownIntent.count == intent.count;

        if (hasValue && sameAction && sameValue)
            return;

        hasValue = true;
        shownIntent = intent;

        switch (intent.type)
        {
            case EnemyActionType.Attack:
                intentBuilder.Clear();
                intentBuilder.Append(intent.targetType == EnemyTargetType.Rear ? "후방" : "전방");
                intentBuilder.Append(intent.targetId);
                intentBuilder.Append(": 피해");
                intentBuilder.Append(intent.value);

                if (intent.count > 1)
                {
                    intentBuilder.Append("x");
                    intentBuilder.Append(intent.count);
                }

                label.SetText(intentBuilder);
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
