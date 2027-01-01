namespace STS2Philosophers;

public enum HumeRouteLedgerVariant
{
    LimitedInference = 0,
    EmpiricalBoundary = 1,
    EmpiricalBoundaryWithBlock = 2,
}

/// <summary>
/// Pure combat state for 【航路记录册】 (HumeRouteLedger):
/// - LimitedInference (有限推断): Before your first active draw each turn, predict top card type
///   (Attack, Skill, or Power); if correct, gain 1 Energy and add an upgraded 0-cost temporary copy to hand.
/// - EmpiricalBoundary (经验边界): Before drawing each turn, inspect top 3 of draw pile and put any on bottom;
///   first time this turn you play a card drawn from those inspected cards, gain 1 Energy (+8 Block on Act 2 variant).
/// </summary>
internal sealed class HumeRouteLedgerState
{
    internal HumeRouteLedgerState CopyForRelic() => (HumeRouteLedgerState)MemberwiseClone();

    public const decimal EnergyReward = 1m;
    public const decimal BoundaryAct2BlockReward = 8m;
    public const int BoundaryInspectCount = 3;

    public bool LimitedInferenceUsedThisTurn { get; private set; }
    public bool BoundaryInspectedThisTurn { get; private set; }
    public bool BoundaryRewardClaimedThisTurn { get; private set; }

    public static HumeRouteLedgerVariant ParseVariant(string? payload) =>
        payload?.Trim().ToLowerInvariant() switch
        {
            "empirical_boundary" => HumeRouteLedgerVariant.EmpiricalBoundary,
            "empirical_boundary_block" => HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock,
            _ => HumeRouteLedgerVariant.LimitedInference,
        };

    public static string EncodeVariant(HumeRouteLedgerVariant variant) => variant switch
    {
        HumeRouteLedgerVariant.EmpiricalBoundary => "empirical_boundary",
        HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock => "empirical_boundary_block",
        _ => "limited_inference",
    };

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        LimitedInferenceUsedThisTurn = false;
        BoundaryInspectedThisTurn = false;
        BoundaryRewardClaimedThisTurn = false;
    }

    public bool TryClaimLimitedInference()
    {
        if (LimitedInferenceUsedThisTurn) return false;
        LimitedInferenceUsedThisTurn = true;
        return true;
    }

    public bool TryClaimBoundaryInspect()
    {
        if (BoundaryInspectedThisTurn) return false;
        BoundaryInspectedThisTurn = true;
        return true;
    }

    public bool TryClaimBoundaryReward()
    {
        if (!BoundaryInspectedThisTurn || BoundaryRewardClaimedThisTurn) return false;
        BoundaryRewardClaimedThisTurn = true;
        return true;
    }
}
