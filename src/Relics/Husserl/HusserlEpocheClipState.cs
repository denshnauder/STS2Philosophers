namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【悬置夹】 (HusserlEpocheClip):
/// At the start of each turn, you may clip 1 card from your hand and immediately draw 1 card;
/// at the start of next turn, return it to your hand, Upgrade it for this combat, and set its cost to 0 this turn.
/// </summary>
internal sealed class HusserlEpocheClipState
{
    internal HusserlEpocheClipState CopyForRelic() => (HusserlEpocheClipState)MemberwiseClone();

    public bool ClipWindowUsedThisTurn { get; private set; }
    public bool HasClippedCard { get; private set; }
    public bool FreeReturnedCardActiveThisTurn { get; private set; }

    public void BeginCombat()
    {
        ClipWindowUsedThisTurn = false;
        HasClippedCard = false;
        FreeReturnedCardActiveThisTurn = false;
    }

    public void BeginTurn()
    {
        ClipWindowUsedThisTurn = false;
        FreeReturnedCardActiveThisTurn = false;
    }

    public bool TryReleaseClippedCard()
    {
        if (!HasClippedCard) return false;
        HasClippedCard = false;
        FreeReturnedCardActiveThisTurn = true;
        return true;
    }

    public bool TryClaimClipWindow()
    {
        if (ClipWindowUsedThisTurn || HasClippedCard) return false;
        ClipWindowUsedThisTurn = true;
        return true;
    }

    public void RecordClippedCard()
    {
        HasClippedCard = true;
    }
}
