namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【梦稿夹】 (FreudDreamFolder):
/// At the end of each turn, press 1 random card from your discard pile into the folder;
/// at the start of next turn, reveal it: either add it to hand at 0 cost this turn,
/// or Exhaust it for this combat and draw 2 cards.
/// </summary>
internal sealed class FreudDreamFolderState
{
    internal FreudDreamFolderState CopyForRelic() => (FreudDreamFolderState)MemberwiseClone();

    public const decimal ExhaustDrawCount = 2m;

    public bool HasPressedCard { get; private set; }
    public bool RevealedThisTurn { get; private set; }

    public void BeginCombat()
    {
        HasPressedCard = false;
        RevealedThisTurn = false;
    }

    public void BeginTurn()
    {
        RevealedThisTurn = false;
    }

    public void RecordPressedCard()
    {
        HasPressedCard = true;
    }

    public bool TryClaimReveal()
    {
        if (!HasPressedCard || RevealedThisTurn) return false;
        HasPressedCard = false;
        RevealedThisTurn = true;
        return true;
    }
}
