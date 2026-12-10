internal static class SingleAttackPattern
{
    internal static readonly Step Action =
        new Step(EnemyActionType.Attack, amount: 5, hitCount: 1);
}
