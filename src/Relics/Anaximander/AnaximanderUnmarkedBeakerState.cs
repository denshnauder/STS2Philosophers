namespace STS2Philosophers;

internal sealed class AnaximanderUnmarkedBeakerState
{
    public const int PlatingReward = 6;

    public bool TurnStartClaimed { get; private set; }

    public void BeginCombat()
    {
        TurnStartClaimed = false;
    }

    public void BeginTurn()
    {
        TurnStartClaimed = false;
    }

    public bool TryClaimTurnStart()
    {
        if (TurnStartClaimed) return false;
        TurnStartClaimed = true;
        return true;
    }

    internal AnaximanderUnmarkedBeakerState Copy() => (AnaximanderUnmarkedBeakerState)MemberwiseClone();
}
