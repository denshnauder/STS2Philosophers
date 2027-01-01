namespace STS2Philosophers;

/// <summary>
/// Combat state for 【剪接底片】 (BenjaminSplicedNegative):
/// At the end of each turn, you may choose 1 of the last 3 cards added to your Discard Pile,
/// place it on top of your Draw Pile, upgrade it for this combat, and gain 5 Stretch at the start of next turn.
/// </summary>
internal sealed class BenjaminSplicedNegativeState
{
    public const int RecentDiscardWindow = 3;
    public const decimal NextTurnStretchAmount = 5m;

    public bool TurnEndClaimed { get; private set; }
    public bool NextTurnStretchArmed { get; private set; }

    public void BeginCombat()
    {
        TurnEndClaimed = false;
        NextTurnStretchArmed = false;
    }

    public void BeginTurn()
    {
        TurnEndClaimed = false;
    }

    public void EndCombat()
    {
        TurnEndClaimed = false;
        NextTurnStretchArmed = false;
    }

    public bool TryClaimTurnEnd()
    {
        if (TurnEndClaimed) return false;
        TurnEndClaimed = true;
        return true;
    }

    public void ArmNextTurnStretch() => NextTurnStretchArmed = true;

    public bool TryConsumeNextTurnStretch()
    {
        if (!NextTurnStretchArmed) return false;
        NextTurnStretchArmed = false;
        return true;
    }

    internal BenjaminSplicedNegativeState Copy() => (BenjaminSplicedNegativeState)MemberwiseClone();
}
