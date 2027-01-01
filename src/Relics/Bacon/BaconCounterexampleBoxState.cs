namespace STS2Philosophers;

/// <summary>
/// Per-turn combat state for 【反例匣】 (BaconCounterexampleBox):
/// Before drawing each turn, look at the top 3 cards of your Draw Pile:
/// add 1 to hand, discard 1, and put 1 back on top;
/// if the card added to hand and the card discarded have different types, gain 5 Vigor and 5 Stretch.
/// </summary>
internal sealed class BaconCounterexampleBoxState
{
    internal BaconCounterexampleBoxState CopyForRelic() => (BaconCounterexampleBoxState)MemberwiseClone();

    public const int InspectCount = 3;
    public const decimal VigorAmount = 5m;
    public const decimal StretchAmount = 5m;

    public bool TriggeredThisTurn { get; private set; }

    public void BeginCombat() => TriggeredThisTurn = false;
    public void BeginTurn() => TriggeredThisTurn = false;
    public void EndCombat() => TriggeredThisTurn = false;

    public bool TryClaimTurnDraw()
    {
        if (TriggeredThisTurn) return false;
        TriggeredThisTurn = true;
        return true;
    }

    public static bool ShouldGrantDifferentTypeBonus(int handCardType, int discardedCardType) =>
        handCardType != discardedCardType;
}
