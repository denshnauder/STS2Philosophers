namespace STS2Philosophers;

/// <summary>
/// Per-turn combat state for 【瞭望孔】 (FoucaultPeephole):
/// At the start of each turn, for each enemy intending to attack, gain 4 Plating;
/// for each enemy with a non-attack intent, gain 4 Vigor and draw 1 card (up to 2 cards drawn per turn).
/// </summary>
internal sealed class FoucaultPeepholeState
{
    public const decimal PlatingPerAttackingEnemy = 4m;
    public const decimal VigorPerNonAttackingEnemy = 4m;
    public const int MaxDrawPerTurn = 2;

    public bool TriggeredThisTurn { get; private set; }

    public void BeginCombat() => TriggeredThisTurn = false;
    public void BeginTurn() => TriggeredThisTurn = false;
    public void EndCombat() => TriggeredThisTurn = false;

    public (decimal Plating, decimal Vigor, int Draw) EvaluateTurnStart(int attackingEnemies, int nonAttackingEnemies)
    {
        if (TriggeredThisTurn) return (0m, 0m, 0);
        TriggeredThisTurn = true;
        int atk = Math.Max(0, attackingEnemies);
        int nonAtk = Math.Max(0, nonAttackingEnemies);
        return (
            atk * PlatingPerAttackingEnemy,
            nonAtk * VigorPerNonAttackingEnemy,
            Math.Min(MaxDrawPerTurn, nonAtk));
    }

    internal FoucaultPeepholeState Copy() => (FoucaultPeepholeState)MemberwiseClone();
}
