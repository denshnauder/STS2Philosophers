namespace STS2Philosophers;

internal sealed class NewtonTideRulerState
{
    internal NewtonTideRulerState CopyForRelic() => (NewtonTideRulerState)MemberwiseClone();

    public const int OddVigor = 6;
    public const int OddDraw = 1;
    public const int EvenPlating = 6;
    public const int EvenStretch = 6;

    public int LastResolvedTurn { get; private set; }

    public void BeginCombat()
    {
        LastResolvedTurn = 0;
    }

    public bool TryClaimTurn(int turnNumber)
    {
        if (turnNumber <= 0 || turnNumber == LastResolvedTurn) return false;
        LastResolvedTurn = turnNumber;
        return true;
    }
}
