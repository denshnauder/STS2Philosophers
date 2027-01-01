namespace STS2Philosophers;

internal sealed class LeviStraussWovenSplineState
{
    internal LeviStraussWovenSplineState CopyForRelic() => (LeviStraussWovenSplineState)MemberwiseClone();

    public const int PlayedStretchAmount = 4;
    public const int PlayedRegenAmount = 2;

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
