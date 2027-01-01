namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【两份署名】 (BeauvoirTwoSignatures):
/// - First 0-cost card played each turn grants 8 Vigor and draws 1 card.
/// - First >=2-cost card played each turn grants 10 Block and retains your Block at start of next turn.
/// </summary>
internal sealed class BeauvoirTwoSignaturesState
{
    internal BeauvoirTwoSignaturesState CopyForRelic() => (BeauvoirTwoSignaturesState)MemberwiseClone();

    public const decimal ZeroCostVigor = 8m;
    public const decimal ZeroCostDraw = 1m;
    public const decimal HighCostBlock = 10m;
    public const int HighCostThreshold = 2;

    public bool ZeroCostTriggeredThisTurn { get; private set; }
    public bool HighCostTriggeredThisTurn { get; private set; }
    public bool RetainBlockNextTurn { get; private set; }

    public void BeginCombat()
    {
        RetainBlockNextTurn = false;
        BeginTurn();
    }

    public void BeginTurn()
    {
        ZeroCostTriggeredThisTurn = false;
        HighCostTriggeredThisTurn = false;
    }

    public void ClearRetainBlockAfterTurnStart()
    {
        RetainBlockNextTurn = false;
    }

    public bool TryClaimZeroCost()
    {
        if (ZeroCostTriggeredThisTurn) return false;
        ZeroCostTriggeredThisTurn = true;
        return true;
    }

    public bool TryClaimHighCost()
    {
        if (HighCostTriggeredThisTurn) return false;
        HighCostTriggeredThisTurn = true;
        RetainBlockNextTurn = true;
        return true;
    }
}
