namespace STS2Philosophers;

internal enum KantCityGateRuleVariant
{
    Weigh,
    Urgent,
}

internal sealed class KantCityGateRuleState
{
    internal KantCityGateRuleState CopyForRelic() => (KantCityGateRuleState)MemberwiseClone();

    public const int WeighTurnStartEnergy = 1;
    public const int WeighMaxSameCostDrawsPerTurn = 2;
    public const int UrgentMinCost = 2;

    public int? LastPlayedCostThisTurn { get; private set; }
    public int SameCostDrawsThisTurn { get; private set; }
    public bool FirstHighCostResolvedThisTurn { get; private set; }

    public void BeginCombat()
    {
        LastPlayedCostThisTurn = null;
        SameCostDrawsThisTurn = 0;
        FirstHighCostResolvedThisTurn = false;
    }

    public void BeginTurn()
    {
        LastPlayedCostThisTurn = null;
        SameCostDrawsThisTurn = 0;
        FirstHighCostResolvedThisTurn = false;
    }

    public bool ObserveWeighCardPlayed(int energyCost)
    {
        bool shouldDraw = false;
        if (LastPlayedCostThisTurn.HasValue
            && LastPlayedCostThisTurn.Value == energyCost
            && SameCostDrawsThisTurn < WeighMaxSameCostDrawsPerTurn)
        {
            SameCostDrawsThisTurn++;
            shouldDraw = true;
        }
        LastPlayedCostThisTurn = energyCost;
        return shouldDraw;
    }

    public bool TryClaimUrgentHighCostPlay(bool isAttackOrSkill, int effectiveCost)
    {
        if (!isAttackOrSkill || effectiveCost < UrgentMinCost || FirstHighCostResolvedThisTurn)
            return false;
        FirstHighCostResolvedThisTurn = true;
        return true;
    }

    public static KantCityGateRuleVariant ParseVariant(string? payload) =>
        string.Equals(payload, "urgent", StringComparison.OrdinalIgnoreCase)
            ? KantCityGateRuleVariant.Urgent
            : KantCityGateRuleVariant.Weigh;

    public static string EncodeVariant(KantCityGateRuleVariant variant) =>
        variant == KantCityGateRuleVariant.Urgent ? "urgent" : "weigh";
}
