namespace STS2Philosophers;

internal sealed class CarnapTranslationTableState
{
    internal CarnapTranslationTableState CopyForRelic() => (CarnapTranslationTableState)MemberwiseClone();

    public const int SwapBonusAmount = 5;

    private bool _swappedThisTurn;

    public void BeginCombat() => _swappedThisTurn = false;
    public void BeginTurn() => _swappedThisTurn = false;

    public bool TryClaimTurnSwap()
    {
        if (_swappedThisTurn) return false;
        _swappedThisTurn = true;
        return true;
    }
}
