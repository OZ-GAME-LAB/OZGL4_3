using TMPro;
using UnityEngine;

public class EnemyIntentView : MonoBehaviour
{
    [SerializeField] private TextMeshPro label;

    public void Show(EnemyIntent intent)
    {
        if (label == null)
            return;

        switch (intent.type)
        {
            case EnemyActionType.Attack:
                label.text = intent.count <= 1 ? $"대상 {intent.targetId}: 피해 {intent.value}" : $"대상 {intent.targetId}: 피해 {intent.value}x{intent.count}";
                break;

            case EnemyActionType.Defend:
                label.text = $"방어도 {intent.value}";
                break;

            case EnemyActionType.Buff:
                label.text = $"공격력 증가 {intent.value}";
                break;

            default:
                Clear();
                break;
        }
    }

    public void Clear()
    {
        if (label != null)
            label.text = "";
    }
}
