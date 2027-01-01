namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【盲杖】 (MerleauPontyBlindCane):
/// - Before hand draw each turn, look at the top 2 cards of your draw pile and optionally discard any.
/// - Whenever you discard a card, gain 4 Vigor and 4 Stretch (up to 2 times per turn).
/// </summary>
internal sealed class MerleauPontyBlindCaneState
{
    internal MerleauPontyBlindCaneState CopyForRelic() => (MerleauPontyBlindCaneState)MemberwiseClone();

    public const int TopInspectCount = 2;
    public const decimal VigorPerDiscard = 4m;
    public const decimal StretchPerDiscard = 4m;
    public const int MaxDiscardTriggersPerTurn = 2;

    public bool TopCheckedThisTurn { get; private set; }
    public int DiscardTriggersThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        TopCheckedThisTurn = false;
        DiscardTriggersThisTurn = 0;
    }

    public bool TryClaimTopCheck()
    {
        if (TopCheckedThisTurn) return false;
        TopCheckedThisTurn = true;
        return true;
    }

    public bool TryClaimDiscardTrigger()
    {
        if (DiscardTriggersThisTurn >= MaxDiscardTriggersPerTurn) return false;
        DiscardTriggersThisTurn++;
        return true;
    }
}
