namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【空行囊】 (DiogenesEmptyPack):
/// For each empty potion slot, gain 3 Plating and 3 Vigor at the start of each turn.
/// If all potion slots are empty, also draw 1 extra card at the start of each turn.
/// </summary>
internal sealed class DiogenesEmptyPackState
{
    public const decimal PlatingPerEmptySlot = 3m;
    public const decimal VigorPerEmptySlot = 3m;
    public const decimal AllEmptyDraw = 1m;

    public bool TurnStartClaimed { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn() => TurnStartClaimed = false;

    public bool TryClaimTurnStart()
    {
        if (TurnStartClaimed) return false;
        TurnStartClaimed = true;
        return true;
    }

    internal DiogenesEmptyPackState Copy() => (DiogenesEmptyPackState)MemberwiseClone();
}
