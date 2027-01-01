namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【试桥短杖】 (PyrrhoBridgeStaff):
/// At the start of the first 2 turns of each combat, gain 1 Intangible each turn;
/// you can play at most 4 cards per turn.
/// </summary>
internal sealed class PyrrhoBridgeStaffState
{
    public const int OpeningIntangibleTurns = 2;
    public const decimal IntangibleAmount = 1m;
    public const int MaxCardsPerTurn = 4;

    public int TurnNumber { get; private set; }
    public bool IntangibleClaimedThisTurn { get; private set; }
    public int CardsPlayedThisTurn { get; private set; }

    public void BeginCombat()
    {
        TurnNumber = 0;
        IntangibleClaimedThisTurn = false;
        CardsPlayedThisTurn = 0;
    }

    public void BeginTurn()
    {
        TurnNumber++;
        IntangibleClaimedThisTurn = false;
        CardsPlayedThisTurn = 0;
    }

    public bool TryClaimOpeningIntangible()
    {
        if (IntangibleClaimedThisTurn || TurnNumber is < 1 or > OpeningIntangibleTurns)
            return false;
        IntangibleClaimedThisTurn = true;
        return true;
    }

    public bool CanPlayAnotherCard() => CardsPlayedThisTurn < MaxCardsPerTurn;

    public void RecordCardPlayed() => CardsPlayedThisTurn++;

    internal PyrrhoBridgeStaffState Copy() => (PyrrhoBridgeStaffState)MemberwiseClone();
}
