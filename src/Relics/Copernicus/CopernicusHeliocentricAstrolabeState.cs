namespace STS2Philosophers;

internal sealed class CopernicusHeliocentricAstrolabeState
{
    public const int MaxTriggersPerCombat = 3;
    public const int EnergyReward = 1;
    public const int CostReduction = 1;

    public int TriggersRemaining { get; private set; } = MaxTriggersPerCombat;
    public bool TriggeredThisTurn { get; private set; }

    public void BeginCombat()
    {
        TriggersRemaining = MaxTriggersPerCombat;
        TriggeredThisTurn = false;
    }

    public void BeginTurn()
    {
        TriggeredThisTurn = false;
    }

    public bool TryTrigger()
    {
        if (TriggeredThisTurn || TriggersRemaining <= 0) return false;
        TriggeredThisTurn = true;
        TriggersRemaining--;
        return true;
    }

    internal CopernicusHeliocentricAstrolabeState Copy() => (CopernicusHeliocentricAstrolabeState)MemberwiseClone();
}
