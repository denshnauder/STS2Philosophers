namespace STS2Philosophers;

internal sealed class GorgiasSealedWaxStampState
{
    internal GorgiasSealedWaxStampState CopyForRelic() => (GorgiasSealedWaxStampState)MemberwiseClone();

    public const int MissVigorAmount = 6;
    public const int MissStretchAmount = 6;

    private bool _declaredThisTurn;

    public void BeginCombat() => _declaredThisTurn = false;
    public void BeginTurn() => _declaredThisTurn = false;

    public bool TryClaimTurnDeclaration()
    {
        if (_declaredThisTurn) return false;
        _declaredThisTurn = true;
        return true;
    }
}
