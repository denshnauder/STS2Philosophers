namespace STS2Philosophers;

internal sealed class DemocritusVoidBoardState
{
    public const int HandLimit = 10;
    public const int EmptySlotsPerStep = 2;
    public const int VigorPerStep = 2;
    public const int StretchPerStep = 2;
    public const int MaxHandSizeForDraw = 4;
    public const int DrawReward = 2;

    public int PendingVigor { get; private set; }
    public int PendingStretch { get; private set; }
    public bool TurnEndClaimed { get; private set; }
    public bool FirstPlayClaimed { get; private set; }

    public void BeginCombat()
    {
        PendingVigor = 0;
        PendingStretch = 0;
        TurnEndClaimed = false;
        FirstPlayClaimed = false;
    }

    public void BeginTurn()
    {
        TurnEndClaimed = false;
        FirstPlayClaimed = false;
    }

    public bool TryClaimTurnEnd(int currentHandCount)
    {
        if (TurnEndClaimed) return false;
        TurnEndClaimed = true;
        int empty = Math.Max(0, HandLimit - currentHandCount);
        int steps = empty / EmptySlotsPerStep;
        PendingVigor = steps * VigorPerStep;
        PendingStretch = steps * StretchPerStep;
        return steps > 0;
    }

    public bool TryConsumePendingStartRewards(out int vigor, out int stretch)
    {
        vigor = PendingVigor;
        stretch = PendingStretch;
        PendingVigor = 0;
        PendingStretch = 0;
        return vigor > 0 || stretch > 0;
    }

    public bool TryClaimFirstPlay()
    {
        if (FirstPlayClaimed) return false;
        FirstPlayClaimed = true;
        return true;
    }

    internal DemocritusVoidBoardState Copy() => (DemocritusVoidBoardState)MemberwiseClone();
}
