namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【第二枚观测印】 (BerkeleySecondObserverSeal):
/// At combat start, gain 2 Buffer. At the end of each turn, choose up to 2 cards in hand
/// to Retain until next turn, and reduce their Energy cost by 1 next turn.
/// </summary>
internal sealed class BerkeleySecondObserverSealState
{
    internal BerkeleySecondObserverSealState CopyForRelic() => (BerkeleySecondObserverSealState)MemberwiseClone();

    public const decimal OpeningBuffer = 2m;
    public const int MaxRetainSelect = 2;
    public const decimal NextTurnCostReduction = 1m;

    public bool OpeningClaimed { get; private set; }
    public bool RetainCheckedThisTurn { get; private set; }

    public void BeginCombat()
    {
        OpeningClaimed = false;
        RetainCheckedThisTurn = false;
    }

    public void BeginTurn()
    {
        RetainCheckedThisTurn = false;
    }

    public bool TryClaimOpening()
    {
        if (OpeningClaimed) return false;
        OpeningClaimed = true;
        return true;
    }

    public bool TryClaimRetainWindow()
    {
        if (RetainCheckedThisTurn) return false;
        RetainCheckedThisTurn = true;
        return true;
    }
}
