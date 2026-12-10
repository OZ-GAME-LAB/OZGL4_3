using System.Collections.Generic;
using TMPro;
using UnityEngine;

public interface IDamageReceiver
{
    void TakeDamage(float damage);
}

public class EnemyController : MonoBehaviour, IDamageReceiver
{
    [SerializeField] private EnemyBaseData data;
    [SerializeField] private EnemyPatternData patternData;
    [SerializeField] protected TextMeshPro intentText;

    protected EnemyStats stats;

    // 패턴 큐
    protected readonly Queue<Step> actionQueue = new Queue<Step>();

    protected virtual void Awake()
    {
        if (intentText != null)
            intentText.text = "";

        if (data == null)
        {
            Debug.LogWarning("EnemyBaseData 연결 안됨");
            return;
        }

        stats = new EnemyStats(data);
    }

    public virtual EnemyIntent GetIntent(int turnNumber, int targetId)
    {
        if (stats == null || stats.IsDead || turnNumber < 1 || actionQueue.Count == 0)
            return default;

        Step action = actionQueue.Peek();

        return new EnemyIntent(action.actionType, targetId, action.value, action.count);
    }

    public void ShowIntent(EnemyIntent intent)
    {
        if (intentText == null)
            return;

        if (stats == null || stats.IsDead)
        {
            intentText.text = "";
            return;
        }
        
        switch(intent.type)
        {
            case EnemyActionType.Attack:
                intentText.text = $"Target {intent.targetId}: {intent.value}x{intent.count} damage";
                break;
            case EnemyActionType.Defend:
                intentText.text = $"Gain {intent.value} Block";
                break;
            case EnemyActionType.Buff:
                intentText.text = $"Gain {intent.value} Attack";
                break;
                // 추 후 디버프 추가 예정
            default:
                intentText.text = "";
                break;
        }
    }

    protected void AdvancePattern()
    {
        if (actionQueue.Count == 0)
            return;

        actionQueue.Enqueue(actionQueue.Dequeue());
    }

    public void TakeDamage(float damage)
    {
        stats.TakeDamage(damage);

        if (stats.IsDead && intentText != null)
            intentText.text = "";
    }
}
