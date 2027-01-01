namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【改口的签条】 (LacanRevisedSlip):
/// The first time you play a single-target Attack each turn, apply 4 Neurosurge (精神过载)
/// to the target and set 1 random other card in hand to 0 cost this turn;
/// if there are at least 2 enemies, also apply 4 Neurosurge to another random enemy.
/// </summary>
internal sealed class LacanRevisedSlipState
{
    internal LacanRevisedSlipState CopyForRelic() => (LacanRevisedSlipState)MemberwiseClone();

    public const decimal NeurosurgeAmount = 4m;

    public bool TriggeredThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        TriggeredThisTurn = false;
    }

    public bool TryClaimFirstSingleTargetAttack()
    {
        if (TriggeredThisTurn) return false;
        TriggeredThisTurn = true;
        return true;
    }
}
