internal static class DoubleAttackPattern
{
    internal static readonly Step Action =
        new Step(EnemyActionType.Attack, amount: 1, hitCount: 2);
}
