namespace STS2Philosophers;

internal sealed class SchellingSproutingMoldState
{
    public const int RegenReward = 2;

    public bool TurnEndClaimed { get; private set; }

    public void BeginCombat()
    {
        TurnEndClaimed = false;
    }

    public void BeginTurn()
    {
        TurnEndClaimed = false;
    }

    public bool TryClaimTurnEnd()
    {
        if (TurnEndClaimed) return false;
        TurnEndClaimed = true;
        return true;
    }

    internal SchellingSproutingMoldState Copy() => (SchellingSproutingMoldState)MemberwiseClone();
}
