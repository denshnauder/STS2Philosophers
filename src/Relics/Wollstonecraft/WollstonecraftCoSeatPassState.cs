namespace STS2Philosophers;

/// <summary>
/// Per-turn combat state for 【同席入学证】 (WollstonecraftCoSeatPass):
/// Every card reward offers upgraded candidates; the first unupgraded card
/// you play each turn is upgraded for the rest of combat and draws 1 card.
/// </summary>
internal sealed class WollstonecraftCoSeatPassState
{
    public const int DrawAmount = 1;

    public bool TriggeredThisTurn { get; private set; }

    public void BeginCombat()
    {
        TriggeredThisTurn = false;
    }

    public void BeginTurn()
    {
        TriggeredThisTurn = false;
    }

    public void EndCombat()
    {
        TriggeredThisTurn = false;
    }

    public bool TryClaimFirstUnupgradedPlay(bool isUpgraded)
    {
        if (isUpgraded || TriggeredThisTurn)
            return false;

        TriggeredThisTurn = true;
        return true;
    }

    internal WollstonecraftCoSeatPassState Copy() => (WollstonecraftCoSeatPassState)MemberwiseClone();
}
