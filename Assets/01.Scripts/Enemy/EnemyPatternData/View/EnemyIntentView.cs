using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class EnemyIntentView : MonoBehaviour
{
    [SerializeField] private TextMeshPro label;
    [SerializeField] private Transform uiAnchor;

    private readonly StringBuilder intentBuilder = new(256);
    private readonly List<EnemyIntent> shownIntents = new(8);

    private EnemyIntentPanel panel;

    private bool isManagerSubscribed;

    private void Start()
    {
        SubscribeManager();
    }

    private void SubscribeManager()
    {
        if (isManagerSubscribed || UIManager.Instance == null)
            return;

        UIManager.Instance.CanvasRegistered -= RefreshDisplay;
        UIManager.Instance.CanvasRegistered += RefreshDisplay;
        isManagerSubscribed = true;
    }

    public void Show(List<EnemyIntent> intents)
    {
        if (intents == null || intents.Count == 0)
        {
            Clear();
            return;
        }

        SubscribeManager();

        if (IsSameDisplay(intents))
            return;

        shownIntents.Clear();
        shownIntents.AddRange(intents);

        RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        if (shownIntents.Count == 0)
            return;

        if (UIManager.Instance != null && uiAnchor != null)
        {
            if (panel == null)
                panel = UIManager.Instance.RentEnemyPanel(uiAnchor);

            if (panel != null && panel.TryShow(shownIntents))
            {
                if (label != null)
                    label.enabled = false;

                return;
            }
        }

        // 아이콘을 표시할 수 없을 때 기존 텍스트 사용
        ReleasePanel();
        ShowText();
    }

    private void ShowText()
    {
        if (label == null)
            return;

        intentBuilder.Clear();

        for (int i = 0; i < shownIntents.Count; i++)
        {
            if (i > 0)
                intentBuilder.AppendLine();

            AppendAction(shownIntents[i]);
        }

        label.enabled = true;
        label.SetText(intentBuilder);
    }

    //public void Show(List<EnemyIntent> intents)
    //{
    //    if (label == null)
    //        return;

    //    if (intents == null || intents.Count == 0)
    //    {
    //        Clear();
    //        return;
    //    }

    //    if (IsSameDisplay(intents))
    //        return;

    //    intentBuilder.Clear();

    //    for (int i = 0; i < intents.Count; i++)
    //    {
    //        if (i > 0)
    //            intentBuilder.AppendLine();

    //        AppendAction(intents[i]);
    //    }

    //    label.SetText(intentBuilder);

    //    shownIntents.Clear();
    //    shownIntents.AddRange(intents);        
    //}

    #region Append Method
    private void AppendAction(EnemyIntent intent)
    {
        switch (intent.type)
        {
            case EnemyActionType.Attack:
                AppendTarget(intent);
                intentBuilder.Append("피해 ");
                intentBuilder.Append(intent.value);

                if (intent.count > 1)
                    AppendCount(intent);
                break;

            case EnemyActionType.Defend:
                intentBuilder.Append("방어도 ");
                intentBuilder.Append(intent.value);
                break;

            case EnemyActionType.Buff:
                if (intent.targetType == EnemyTargetType.All)
                    intentBuilder.Append("적 전체 ");

                intentBuilder.Append("공격력 증가 ");
                intentBuilder.Append(intent.value);
                break;

            case EnemyActionType.Debuff:
                AppendDebuff(intent);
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

    private void AppendDebuff(EnemyIntent intent)
    {
        AppendTarget(intent);

        intentBuilder.Append(DebuffText.GetName(intent.debuffType));
        intentBuilder.Append(' ');
        intentBuilder.Append(intent.value);

        if (intent.count > 1)
            AppendCount(intent);
    }

    private void AppendCount(EnemyIntent intent)
    {
        intentBuilder.Append("x");
        intentBuilder.Append(intent.count);
    }
    #endregion    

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
        ReleasePanel();

        shownIntents.Clear();

        if (label != null)
            label.SetText(string.Empty);
    }

    //public void Clear()
    //{
    //    if (label != null)
    //        label.SetText(string.Empty);

    //    shownIntents.Clear();
    //}

    private void ReleasePanel()
    {
        if (panel == null)
            return;

        if (UIManager.Instance != null)
            UIManager.Instance.ReturnEnemyPanel(panel, uiAnchor);

        panel = null;
    }

    private void OnDisable()
    {
        if (isManagerSubscribed && UIManager.Instance != null)
            UIManager.Instance.CanvasRegistered -= RefreshDisplay;

        isManagerSubscribed = false;

        Clear();
    }
}
