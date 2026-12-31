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

    private readonly List<BattleUnit> targets = new(4);
    private readonly List<EnemyIntent> displayIntents = new(8);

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

    public void RegisterTargets(BattleUnit target)
    {
        if (target == null || targets.Contains(target))
            return;

        targets.Add(target);

        target.DamagePreviewChanged -= HandleDamagePreviewChanged;
        target.DamagePreviewChanged += HandleDamagePreviewChanged;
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

        BuildDisplayIntents();

        if (UIManager.Instance != null && uiAnchor != null)
        {
            if (panel == null)
                panel = UIManager.Instance.RentEnemyPanel(uiAnchor);

            if (panel != null && panel.TryShow(displayIntents))
            {
                if (label != null)
                    label.enabled = false;

                return;
            }
        }

        ReleasePanel();
        ShowText();
    }

    private void ShowText()
    {
        if (label == null)
            return;

        intentBuilder.Clear();

        for (int i = 0; i < displayIntents.Count; i++)
        {
            if (i > 0)
                intentBuilder.AppendLine();

            AppendAction(displayIntents[i]);
        }

        label.enabled = true;
        label.SetText(intentBuilder);
    }

    #region Append Method
    private void AppendAction(EnemyIntent intent)
    {
        switch (intent.type)
        {
            case EnemyActionType.Attack:
                AppendAttack(intent);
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

    private void AppendAttack(EnemyIntent intent)
    {
        AppendTarget(intent);

        if (intent.isChargeAttack && intent.isChargeInterrupted)
        {
            intentBuilder.Append("차지 중단");
            return;
        }

        intentBuilder.Append(intent.isChargeAttack ? "차지 피해 " : "피해 ");

        bool hasRange = intent.displayMaxValue > intent.value;
        bool needsParentheses = hasRange && intent.count > 1;

        if (needsParentheses)
            intentBuilder.Append('(');

        intentBuilder.Append(intent.value);

        if (hasRange)
        {
            intentBuilder.Append('~');
            intentBuilder.Append(intent.displayMaxValue);
        }

        if (needsParentheses)
            intentBuilder.Append(')');

        if (intent.count > 1)
            AppendCount(intent);

        if (intent.isChargeAttack)
        {
            intentBuilder.Append(" · 저지 ");
            intentBuilder.Append(intent.chargeBreakRemaining);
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

    private void BuildDisplayIntents()
    {
        displayIntents.Clear();

        foreach (EnemyIntent original in shownIntents)
        {
            EnemyIntent display = original;
            display.displayMaxValue = 0f;

            if (original.isChargeAttack && original.isChargeInterrupted)
            {
                display.value = 0f;
                display.displayMaxValue = 0f;
            }
            else if (original.type == EnemyActionType.Attack)
                ApplyDamagePreview(ref display);

            displayIntents.Add(display);
        }
    }

    private void ApplyDamagePreview(ref EnemyIntent display)
    {
        int min = int.MaxValue;
        int max = 0;

        foreach (BattleUnit target in targets)
        {
            if (target.IsDead)
                continue;

            bool isTarget =
                display.targetType == EnemyTargetType.All ||
                target.Id == display.targetId;

            if (!isTarget)
                continue;

            int damage = target
                .PreviewDamage((int)display.value, display.count)
                .DamagePerHit;

            min = Mathf.Min(min, damage);
            max = Mathf.Max(max, damage);
        }

        if (min == int.MaxValue)
            return;

        display.value = min;
        display.displayMaxValue = max;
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

            bool sameCharge = previous.isChargeAttack == current.isChargeAttack && previous.isChargeInterrupted == current.isChargeInterrupted && previous.chargeBreakRemaining == current.chargeBreakRemaining;

            if (!sameAction || !sameValue || !sameDebuff || !sameCharge)
                return false;
        }

        return true;
    }

    public void Clear()
    {
        ReleasePanel();

        shownIntents.Clear();
        displayIntents.Clear();

        if (label != null)
            label.SetText(string.Empty);
    }
    
    public void ClearTargets()
    {
        foreach (BattleUnit target in targets)
            target.DamagePreviewChanged -= HandleDamagePreviewChanged;

        targets.Clear();
    }

    private void ReleasePanel()
    {
        if (panel == null)
            return;

        if (UIManager.Instance != null)
            UIManager.Instance.ReturnEnemyPanel(panel, uiAnchor);

        panel = null;
    }

    private void HandleDamagePreviewChanged(int targetId)
    {
        if (!isActiveAndEnabled)
            return;

        foreach (EnemyIntent intent in shownIntents)
        {
            if (intent.type != EnemyActionType.Attack)
                continue;

            if (intent.targetType == EnemyTargetType.All || intent.targetId == targetId)
            {
                RefreshDisplay();
                return;
            }
        }
    }

    private void OnDisable()
    {
        if (isManagerSubscribed && UIManager.Instance != null)
            UIManager.Instance.CanvasRegistered -= RefreshDisplay;

        isManagerSubscribed = false;

        Clear();
    }

    private void OnDestroy()
    {
        ClearTargets();
    }
}
