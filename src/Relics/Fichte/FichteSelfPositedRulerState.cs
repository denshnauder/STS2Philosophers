namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【自订规尺】 (FichteSelfPositedRuler):
/// At combat start, gain 4 Plating. At the end of each turn, if you manually played
/// at most 3 cards this turn, gain 3 Plating and choose 1 card from your discard pile
/// to add to your hand (0 cost next turn).
/// </summary>
internal sealed class FichteSelfPositedRulerState
{
    internal FichteSelfPositedRulerState CopyForRelic() => (FichteSelfPositedRulerState)MemberwiseClone();

    public const decimal OpeningPlating = 4m;
    public const decimal EndTurnPlating = 3m;
    public const int MaxManualPlaysForBonus = 3;

    public bool OpeningClaimed { get; private set; }
    public int ManualPlaysThisTurn { get; private set; }
    public bool EndTurnResolvedThisTurn { get; private set; }

    public void BeginCombat()
    {
        OpeningClaimed = false;
        BeginTurn();
    }

    public void BeginTurn()
    {
        ManualPlaysThisTurn = 0;
        EndTurnResolvedThisTurn = false;
    }

    public bool TryClaimOpening()
    {
        if (OpeningClaimed) return false;
        OpeningClaimed = true;
        return true;
    }

    public void RecordManualPlay() => ManualPlaysThisTurn++;

    public bool TryClaimEndTurnBonus()
    {
        if (EndTurnResolvedThisTurn || ManualPlaysThisTurn > MaxManualPlaysForBonus)
            return false;
        EndTurnResolvedThisTurn = true;
        return true;
    }
}
