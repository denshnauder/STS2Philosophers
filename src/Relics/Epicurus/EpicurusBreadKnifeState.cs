namespace STS2Philosophers;

internal sealed class EpicurusBreadKnifeState
{
    public const int RestSiteHeal = 10;
    public const int MaxCardsForTurnEnd = 3;
    public const int TurnEndHeal = 3;
    public const int TurnEndPlating = 8;

    public int CardsPlayedThisTurn { get; private set; }
    public bool TurnEndClaimed { get; private set; }

    public void BeginCombat()
    {
        CardsPlayedThisTurn = 0;
        TurnEndClaimed = false;
    }

    public void BeginTurn()
    {
        CardsPlayedThisTurn = 0;
        TurnEndClaimed = false;
    }

    public void ObserveCardPlayed()
    {
        CardsPlayedThisTurn++;
    }

    public bool TryClaimTurnEnd()
    {
        if (TurnEndClaimed || CardsPlayedThisTurn > MaxCardsForTurnEnd) return false;
        TurnEndClaimed = true;
        return true;
    }

    internal EpicurusBreadKnifeState Copy() => (EpicurusBreadKnifeState)MemberwiseClone();
}
