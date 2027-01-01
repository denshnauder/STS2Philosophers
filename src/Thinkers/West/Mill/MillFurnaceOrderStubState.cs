namespace STS2Philosophers;

/// <summary>
/// Per-turn combat state for MillFurnaceOrderStub (【封炉令存根】).
/// Grants +1 Energy at start of each player turn (once per turn), and once per round
/// when the player first takes unblocked damage from an enemy OR has a Status card
/// injected by an enemy, applies 2 Weak to that enemy and draws 2 cards.
/// </summary>
internal struct MillFurnaceOrderStubState
{
    public const int WeakAmount = 2;
    public const int DrawAmount = 2;
    public const int EnergyAmount = 1;

    public bool HasGrantedEnergyThisTurn { get; private set; }
    public bool HasTriggeredHarmResponseThisTurn { get; private set; }

    public void BeginCombat()
    {
        HasGrantedEnergyThisTurn = false;
        HasTriggeredHarmResponseThisTurn = false;
    }

    public void BeginTurn()
    {
        HasGrantedEnergyThisTurn = false;
        HasTriggeredHarmResponseThisTurn = false;
    }

    public void Restore(bool energyGranted, bool harmTriggered)
    {
        HasGrantedEnergyThisTurn = energyGranted;
        HasTriggeredHarmResponseThisTurn = harmTriggered;
    }

    public bool TryClaimTurnStartEnergy()
    {
        if (HasGrantedEnergyThisTurn) return false;
        HasGrantedEnergyThisTurn = true;
        return true;
    }

    public bool TryClaimHarmResponse()
    {
        if (HasTriggeredHarmResponseThisTurn) return false;
        HasTriggeredHarmResponseThisTurn = true;
        return true;
    }
}
