using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class EnemyIntentView : MonoBehaviour
{
    [SerializeField] private TextMeshPro label;

    private bool hasValue;
    private EnemyIntent shownIntent;

    private readonly StringBuilder intentBuilder = new(128);
    private readonly List<EnemyIntent> shownIntents = new(4);

    public void Show(List<EnemyIntent> intents)
    {
        if (label == null)
            return;

        if (intents == null || intents.Count == 0)
        {
            Clear();
            return;
        }

        if (IsSameDisplay(intents))
            return;

        intentBuilder.Clear();

        for (int i = 0; i < intents.Count; i++)
        {
            if (i > 0)
                intentBuilder.AppendLine();

            AppendAction(intents[i]);
        }

        label.SetText(intentBuilder);

        shownIntents.Clear();
        shownIntents.AddRange(intents);        
    }

    private void AppendAction(EnemyIntent intent)
    {
        switch (intent.type)
        {
            case EnemyActionType.Attack:
                AppendTarget(intent);
                intentBuilder.Append("피해 ");
                intentBuilder.Append(intent.value);

                if (intent.count > 1)
                {
                    intentBuilder.Append("x");
                    intentBuilder.Append(intent.count);
                }
                break;

            case EnemyActionType.Defend:
                intentBuilder.Append("방어도 ");
                intentBuilder.Append(intent.value);
                break;

            case EnemyActionType.Buff:
                intentBuilder.Append("공격력 증가 ");
                intentBuilder.Append(intent.value);
                break;

            case EnemyActionType.Debuff:
                if (intent.debuffType == DebuffType.Vulnerable)
                {
                    intentBuilder.Append("취약 ");
                    intentBuilder.Append((int)intent.value);

                    if (intent.count > 1)
                    {
                        intentBuilder.Append("x");
                        intentBuilder.Append(intent.count); 
                    }
                }
                else 
                    intentBuilder.Append("미지원 디버프");
                break;

            case EnemyActionType.Stunned:
                intentBuilder.Append("기절");
                break;
        }
    }

    private void AppendTarget(EnemyIntent intent)
    {
        switch (intent.targetType)
        {
            case EnemyTargetType.Front:
                intentBuilder.Append("전방 ");
                break;

            case EnemyTargetType.Rear:
                intentBuilder.Append("후방 ");
                break;

            case EnemyTargetType.All:
                intentBuilder.Append("전체");
                intentBuilder.Append(": ");
                return;
        }

        intentBuilder.Append(intent.targetId);
        intentBuilder.Append(": ");
    }

    private bool IsSameDisplay(List<EnemyIntent> intents)
    {
        if (shownIntents.Count != intents.Count)
            return false;

        for (int i = 0; i < intents.Count; i++)
        {
            EnemyIntent previous = shownIntents[i];
            EnemyIntent current = intents[i];

            bool sameAction = previous.type == current.type && previous.targetId == current.targetId && previous.targetType == current.targetType;

            bool sameValue = previous.value == current.value && previous.count == current.count;

            bool sameDebuff = previous.debuffType == current.debuffType;

            if (!sameAction || !sameValue || !sameDebuff)
                return false;
        }

        return true;
    }

    public void Clear()
    {
        if (label != null)
            label.SetText(string.Empty);

        shownIntents.Clear();
    }
}
