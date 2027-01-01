namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【双层图纸】 (GadamerLayeredBlueprint):
/// - At the start of each combat, draw 1 card from the top and 1 card from the bottom of your draw pile.
/// - First time each turn you play a 2nd distinct CardType, add an upgraded 0-cost Exhaust copy
///   of the earliest card in your discard pile into your hand.
/// </summary>
internal sealed class GadamerLayeredBlueprintState
{
    internal GadamerLayeredBlueprintState CopyForRelic() => (GadamerLayeredBlueprintState)MemberwiseClone();

    public bool OpeningDrawClaimed { get; private set; }
    public int? FirstCardTypeThisTurn { get; private set; }
    public bool SecondTypeTriggeredThisTurn { get; private set; }

    public void BeginCombat()
    {
        OpeningDrawClaimed = false;
        BeginTurn();
    }

    public void BeginTurn()
    {
        FirstCardTypeThisTurn = null;
        SecondTypeTriggeredThisTurn = false;
    }

    public bool TryClaimOpeningDraw()
    {
        if (OpeningDrawClaimed) return false;
        OpeningDrawClaimed = true;
        return true;
    }

    public bool ObserveCardTypePlayed(int cardTypeKey)
    {
        if (SecondTypeTriggeredThisTurn) return false;
        if (FirstCardTypeThisTurn is null)
        {
            FirstCardTypeThisTurn = cardTypeKey;
            return false;
        }
        if (FirstCardTypeThisTurn == cardTypeKey) return false;
        SecondTypeTriggeredThisTurn = true;
        return true;
    }
}
