namespace STS2Philosophers;

internal sealed class DerridaMarginPencilState
{
    internal DerridaMarginPencilState CopyForRelic() => (DerridaMarginPencilState)MemberwiseClone();

    public const int TurnEndThornsAmount = 6;

    private bool _drawnThisTurn;
    private bool _endedThisTurn;

    public void BeginCombat()
    {
        _drawnThisTurn = false;
        _endedThisTurn = false;
    }

    public void BeginTurn()
    {
        _drawnThisTurn = false;
        _endedThisTurn = false;
    }

    public bool TryClaimTurnStartDraw()
    {
        if (_drawnThisTurn) return false;
        _drawnThisTurn = true;
        return true;
    }

    public bool TryClaimTurnEndEffect()
    {
        if (_endedThisTurn) return false;
        _endedThisTurn = true;
        return true;
    }
}
