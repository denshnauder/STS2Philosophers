namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【双面辩筹】 (ProtagorasDualCounter):
/// At the start of each turn, look at the top and bottom card of your draw pile;
/// put 1 into your hand (costing 1 less this turn), discard the other and gain 5 Stretch.
/// </summary>
internal sealed class ProtagorasDualCounterState
{
    public const decimal DiscardStretch = 5m;

    public bool TurnStartClaimed { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn() => TurnStartClaimed = false;

    public bool TryClaimTurnStart()
    {
        if (TurnStartClaimed) return false;
        TurnStartClaimed = true;
        return true;
    }

    internal ProtagorasDualCounterState Copy() => (ProtagorasDualCounterState)MemberwiseClone();
}
