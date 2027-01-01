namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【夜省蜡板】 (SenecaEveningTablet):
/// At the end of each turn, if you have exactly 1 card left in hand,
/// Upgrade it for this combat, Retain it until next turn, and gain 2 Regen and 6 Plating.
/// </summary>
internal sealed class SenecaEveningTabletState
{
    public const decimal EndOfTurnRegen = 2m;
    public const decimal EndOfTurnPlating = 6m;

    public bool EndOfTurnClaimed { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn() => EndOfTurnClaimed = false;

    public bool TryClaimEndOfTurn()
    {
        if (EndOfTurnClaimed) return false;
        EndOfTurnClaimed = true;
        return true;
    }

    internal SenecaEveningTabletState Copy() => (SenecaEveningTabletState)MemberwiseClone();
}
