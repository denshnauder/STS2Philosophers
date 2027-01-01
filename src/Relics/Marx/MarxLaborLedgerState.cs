namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【工时账本】 (MarxLaborLedger):
/// Whenever you spend a cumulative 4 Energy, randomly Upgrade 1 card in hand for this combat,
/// gain 2 Regen, and deal 14 damage to ALL enemies.
/// </summary>
internal sealed class MarxLaborLedgerState
{
    internal MarxLaborLedgerState CopyForRelic() => (MarxLaborLedgerState)MemberwiseClone();

    public const int EnergyThreshold = 4;
    public const decimal RegenAmount = 2m;
    public const decimal AllEnemiesDamage = 14m;

    public int AccumulatedEnergySpent { get; private set; }

    public void BeginCombat() => AccumulatedEnergySpent = 0;

    public int RecordEnergySpent(int energySpent)
    {
        if (energySpent <= 0) return 0;
        AccumulatedEnergySpent += energySpent;
        int triggers = AccumulatedEnergySpent / EnergyThreshold;
        AccumulatedEnergySpent %= EnergyThreshold;
        return triggers;
    }
}
