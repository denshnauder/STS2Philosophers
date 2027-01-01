namespace STS2Philosophers;

/// <summary>
/// Combat state for 【新量表】 (KuhnNewScale):
/// At the start of each combat, upgrade all non-Basic cards in your deck for this combat;
/// the first time each turn you play a card costing 0 or 1, reduce the highest-cost card in your hand to 0 cost this turn and gain 8 Block.
/// </summary>
internal sealed class KuhnNewScaleState
{
    public const decimal BlockAmount = 8m;

    public bool CombatUpgradeClaimed { get; private set; }
    public bool TurnTriggerClaimed { get; private set; }

    public void BeginCombat()
    {
        CombatUpgradeClaimed = false;
        TurnTriggerClaimed = false;
    }

    public void BeginTurn() => TurnTriggerClaimed = false;

    public void EndCombat()
    {
        CombatUpgradeClaimed = false;
        TurnTriggerClaimed = false;
    }

    public bool TryClaimCombatStartUpgrade()
    {
        if (CombatUpgradeClaimed) return false;
        CombatUpgradeClaimed = true;
        return true;
    }

    public bool TryClaimLowCostPlay(int effectiveCost)
    {
        if (effectiveCost is < 0 or > 1 || TurnTriggerClaimed) return false;
        TurnTriggerClaimed = true;
        return true;
    }

    internal KuhnNewScaleState Copy() => (KuhnNewScaleState)MemberwiseClone();
}
