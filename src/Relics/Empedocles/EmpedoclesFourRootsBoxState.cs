namespace STS2Philosophers;

internal sealed class EmpedoclesFourRootsBoxState
{
    public const int VigorAmount = 3;
    public const int StretchAmount = 3;
    public const int RegenAmount = 2;
    public const int PlatingAmount = 3;
    public const int RequiredCardsForRest = 3;

    public bool TurnStartClaimed { get; private set; }
    public bool TurnEndClaimed { get; private set; }
    public int CardsPlayedThisTurn { get; private set; }
    public int[] RemainingRoots { get; private set; } = [];

    public void BeginCombat()
    {
        TurnStartClaimed = false;
        TurnEndClaimed = false;
        CardsPlayedThisTurn = 0;
        RemainingRoots = [];
    }

    public void BeginTurn()
    {
        TurnStartClaimed = false;
        TurnEndClaimed = false;
        CardsPlayedThisTurn = 0;
        RemainingRoots = [];
    }

    public bool TryClaimTurnStart(int[] remainingRoots)
    {
        if (TurnStartClaimed) return false;
        TurnStartClaimed = true;
        RemainingRoots = remainingRoots;
        return true;
    }

    public void ObserveCardPlayed()
    {
        CardsPlayedThisTurn++;
    }

    public bool TryClaimTurnEnd(out int[] remainingRoots)
    {
        remainingRoots = [];
        if (TurnEndClaimed || CardsPlayedThisTurn < RequiredCardsForRest || RemainingRoots.Length == 0)
            return false;
        TurnEndClaimed = true;
        remainingRoots = RemainingRoots;
        RemainingRoots = [];
        return true;
    }

    internal EmpedoclesFourRootsBoxState Copy()
    {
        var copy = (EmpedoclesFourRootsBoxState)MemberwiseClone();
        copy.RemainingRoots = (int[])RemainingRoots.Clone();
        return copy;
    }
}
