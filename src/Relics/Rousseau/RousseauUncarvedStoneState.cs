namespace STS2Philosophers;

internal enum RousseauStoneVariant
{
    None,
    Equality,     // 平等: turn start if |draw - discard| <= 3 -> draw 1 + 4 Plating
    Labor,        // 劳作: turn end if 0 energy left -> next turn start 5 Vigor + 5 Stretch
    Iconoclast,   // 破格: 1st card played each turn with cost >= 2 -> 1 Vulnerable to all enemies + 4 Thorns
    Empirical,    // 实测: before draw each turn -> inspect top 2 of draw pile, may discard 1 and gain 1 Regen
    Preparedness, // 备患: combat start 1 Buffer + 6 Block; end of turn may retain up to 1 Skill
}

internal sealed class RousseauUncarvedStoneState
{
    internal RousseauUncarvedStoneState CopyForRelic() => (RousseauUncarvedStoneState)MemberwiseClone();

    public const int EqualityMaxPileDiff = 3;
    public const int EqualityDrawCount = 1;
    public const int EqualityPlatingAmount = 4;

    public const int LaborVigorAmount = 5;
    public const int LaborStretchAmount = 5;

    public const int IconoclastMinCost = 2;
    public const int IconoclastVulnerableAmount = 1;
    public const int IconoclastThornsAmount = 4;

    public const int EmpiricalInspectCount = 2;
    public const int EmpiricalRegenAmount = 1;

    public const int PreparednessBufferAmount = 1;
    public const int PreparednessBlockAmount = 6;

    private bool _equalityClaimedThisTurn;
    private bool _laborRewardPendingNextTurn;
    private bool _iconoclastClaimedThisTurn;
    private bool _empiricalClaimedThisTurn;
    private bool _preparednessCombatStartClaimed;
    private bool _preparednessRetainClaimedThisTurn;

    public static string EncodeVariant(RousseauStoneVariant variant) => variant switch
    {
        RousseauStoneVariant.Equality => "equality",
        RousseauStoneVariant.Labor => "labor",
        RousseauStoneVariant.Iconoclast => "iconoclast",
        RousseauStoneVariant.Empirical => "empirical",
        RousseauStoneVariant.Preparedness => "preparedness",
        _ => string.Empty,
    };

    public static RousseauStoneVariant ParseVariant(string? payload) => payload switch
    {
        "equality" => RousseauStoneVariant.Equality,
        "labor" => RousseauStoneVariant.Labor,
        "iconoclast" => RousseauStoneVariant.Iconoclast,
        "empirical" => RousseauStoneVariant.Empirical,
        "preparedness" => RousseauStoneVariant.Preparedness,
        _ => RousseauStoneVariant.None,
    };

    public void BeginCombat()
    {
        _equalityClaimedThisTurn = false;
        _laborRewardPendingNextTurn = false;
        _iconoclastClaimedThisTurn = false;
        _empiricalClaimedThisTurn = false;
        _preparednessCombatStartClaimed = false;
        _preparednessRetainClaimedThisTurn = false;
    }

    public void BeginTurn()
    {
        _equalityClaimedThisTurn = false;
        _iconoclastClaimedThisTurn = false;
        _empiricalClaimedThisTurn = false;
        _preparednessRetainClaimedThisTurn = false;
    }

    public bool TryClaimEqualityTurnStart(int drawCount, int discardCount)
    {
        if (_equalityClaimedThisTurn || Math.Abs(drawCount - discardCount) > EqualityMaxPileDiff)
            return false;
        _equalityClaimedThisTurn = true;
        return true;
    }

    public bool ObserveLaborTurnEnd(int remainingEnergy)
    {
        if (remainingEnergy > 0)
            return false;
        _laborRewardPendingNextTurn = true;
        return true;
    }

    public bool TryClaimLaborNextTurnReward()
    {
        if (!_laborRewardPendingNextTurn)
            return false;
        _laborRewardPendingNextTurn = false;
        return true;
    }

    public bool TryClaimIconoclastPlay(int energySpent)
    {
        if (_iconoclastClaimedThisTurn || energySpent < IconoclastMinCost)
            return false;
        _iconoclastClaimedThisTurn = true;
        return true;
    }

    public bool TryClaimEmpiricalInspect()
    {
        if (_empiricalClaimedThisTurn)
            return false;
        _empiricalClaimedThisTurn = true;
        return true;
    }

    public bool TryClaimPreparednessCombatStart()
    {
        if (_preparednessCombatStartClaimed)
            return false;
        _preparednessCombatStartClaimed = true;
        return true;
    }

    public bool TryClaimPreparednessRetain()
    {
        if (_preparednessRetainClaimedThisTurn)
            return false;
        _preparednessRetainClaimedThisTurn = true;
        return true;
    }
}
