using System;
using System.Collections.Generic;

public static class MarkRules
{
    public const int MarkedMultiplier = 2;

    // 버프 → 표식 2배 → 받는 배율 순서
    public static int CalcDamage(int baseValue, int buffBonus, bool targetMarked, bool doubleIfMarked, float takenMultiplier)
    {
        int raw = Math.Max(0, baseValue + buffBonus);
        if (doubleIfMarked && targetMarked) raw *= MarkedMultiplier;
        return Math.Max(0, (int)Math.Round(raw * takenMultiplier));
    }
}

public class EnemyMarks
{
    readonly Dictionary<int, int> _remaining = new Dictionary<int, int>();

    public bool IsMarked(int targetId) => _remaining.TryGetValue(targetId, out int t) && t > 0;

    // 이미 표식이 있으면 지속 시간을 더 긴 쪽으로 갱신
    public void Apply(int targetId, int turns)
    {
        if (turns <= 0) return;

        if (_remaining.TryGetValue(targetId, out int current))
            _remaining[targetId] = Math.Max(current, turns);
        else
            _remaining[targetId] = turns;
    }

    // 적 턴이 끝날 때 호출
    public void TickEnemyTurn()
    {
        var ids = new List<int>(_remaining.Keys);
        foreach (int id in ids)
        {
            _remaining[id]--;
            if (_remaining[id] <= 0) _remaining.Remove(id);
        }
    }

    public void Clear() => _remaining.Clear();
}
