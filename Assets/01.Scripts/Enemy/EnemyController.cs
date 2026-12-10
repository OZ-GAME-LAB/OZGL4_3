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
    [SerializeField] private TextMeshPro intentText;

    private EnemyStats stats;

    internal float NowHp => stats?.NowHp ?? 0f;
    internal float MaxHp => stats?.MaxHp ?? 0f;

    private void Awake()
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

    public EnemyIntent GetIntent(int turnNumber, int targetId)
    {
        if (stats.IsDead || turnNumber < 1)
            return new EnemyIntent(targetId, 0f);

        List<EnemyActionData> actions = patternData == null ? null : patternData.actions;

        if (actions == null || actions.Count == 0)
        {
            Debug.LogWarning("적의 행동 패턴이 존재하지 않음");
            return new EnemyIntent(targetId, 0f);
        }

        int index = (turnNumber - 1) % actions.Count;
        EnemyActionData action = actions[index];

        if (action == null || action.type != EnemyActionType.Attack)
        {
            Debug.LogWarning("현재는 Attack 행동으로만 설정해야 합니다.");
            return new EnemyIntent(targetId, 0f);
        }

        return new EnemyIntent(targetId, Mathf.Max(0f, action.amount));
    }

    public void ShowIntent(EnemyIntent intent)
    {
        if (intentText == null)
            return;

        intentText.text = !stats.IsDead && intent.damage > 0f ? $"대상{intent.targetId} · 공격{intent.damage}" : "";
    }

    public void TakeDamage(float damage)
    {
        stats.TakeDamage(damage);

        if (stats.IsDead && intentText != null)
            intentText.text = "";
    }
}
