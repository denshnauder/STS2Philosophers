namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【总数筹盘】 (BenthamUtilityBoard):
/// At the start of each turn, for each living character (you and all enemies), gain 2 Vigor and 2 Stretch.
/// At the end of each turn, if your HP is higher than any living enemy's current HP, gain 5 Plating.
/// </summary>
internal sealed class BenthamUtilityBoardState
{
    public const decimal VigorPerCharacter = 2m;
    public const decimal StretchPerCharacter = 2m;
    public const decimal EndOfTurnPlating = 5m;

    public bool TurnStartClaimed { get; private set; }
    public bool EndOfTurnClaimed { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        TurnStartClaimed = false;
        EndOfTurnClaimed = false;
    }

    public bool TryClaimTurnStart()
    {
        if (TurnStartClaimed) return false;
        TurnStartClaimed = true;
        return true;
    }

    public bool TryClaimEndOfTurn()
    {
        if (EndOfTurnClaimed) return false;
        EndOfTurnClaimed = true;
        return true;
    }

    internal BenthamUtilityBoardState Copy() => (BenthamUtilityBoardState)MemberwiseClone();
}
