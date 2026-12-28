using System.Collections.Generic;

internal static class BattleTargetResolver
{
    public static BattleUnit GetLivingPlayer(IReadOnlyList<(BattleUnit Unit, PartyMember Member)> playerParty, EnemyTargetType targetType)
    {
        if (targetType != EnemyTargetType.Front && targetType != EnemyTargetType.Rear)
        {
            return null;
        }

        for (int i = 0; i < playerParty.Count; i++)
        {
            int index = targetType == EnemyTargetType.Front ? i : playerParty.Count - 1 - i;
            BattleUnit player = playerParty[index].Unit;

            if (!player.IsDead)
            {
                return player;
            }
        }

        return null;
    }

    public static BattleUnit GetLivingPlayerById(IReadOnlyList<(BattleUnit Unit, PartyMember Member)> playerParty, int unitId)
    {
        for (int i = 0; i < playerParty.Count; i++)
        {
            BattleUnit player = playerParty[i].Unit;

            if (player.Id == unitId && !player.IsDead)
            {
                return player;
            }
        }

        return null;
    }

    public static EnemyController GetLivingEnemy(IReadOnlyList<EnemyController> enemies, IReadOnlyDictionary<EnemyController, BattleUnit> enemyUnits, EnemyTargetType targetType)
    {
        if (targetType != EnemyTargetType.Front && targetType != EnemyTargetType.Rear)
        {
            return null;
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            int index = targetType == EnemyTargetType.Front ? i : enemies.Count - 1 - i;
            EnemyController enemy = enemies[index];

            if (enemy != null && enemyUnits.TryGetValue(enemy, out BattleUnit unit) && !unit.IsDead)
            {
                return enemy;
            }
        }

        return null;
    }
}