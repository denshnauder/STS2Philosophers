namespace STS2Philosophers;

public enum AristotleTabletVariant
{
    None = 0,
    Reference = 1, // 实指
    Diagram = 2,   // 排图
    Contrast = 3,  // 参照
}

internal enum AristotleCostTier
{
    None = 0,
    Zero = 1,
    One = 2,
    TwoPlus = 3,
}

internal enum AristotleReferencePlayOutcome
{
    None,
    LockedTier,
    DiscountConsumed,
    ZeroTierDrawAndStretch,
}

/// <summary>
/// Pure combat state for the three redesigned variants of 【范畴石板】 (AristotleCategoryTablet):
/// - Reference (实指): First manual non-X Attack/Skill/Power each turn locks cost tier (0, 1, 2+);
///   next 2 same-tier cards cost -1; if locked to 0-cost tier, instead draw 1 and gain 4 Stretch.
/// - Diagram (排图): Combat start puts 1 Attack and 1 Skill from draw pile on top of draw pile;
///   first time each turn playing a Skill immediately after an Attack, gain 4 Plating.
/// - Contrast (参照): At end of turn, if Attacks played == Skills played (and both >= 1),
///   gain 5 Vigor and 5 Stretch at the start of next turn.
/// </summary>
internal sealed class AristotleCategoryTabletState
{
    internal AristotleCategoryTabletState CopyForRelic() => (AristotleCategoryTabletState)MemberwiseClone();

    public const int ReferenceTierCharges = 2;
    public const decimal ReferenceZeroTierDraw = 1m;
    public const decimal ReferenceZeroTierStretch = 4m;
    public const decimal DiagramPlatingAmount = 4m;
    public const decimal ContrastVigorAmount = 5m;
    public const decimal ContrastStretchAmount = 5m;

    public AristotleCostTier LockedTierThisTurn { get; private set; }
    public int RemainingTierCharges { get; private set; }

    public bool DiagramOpeningArranged { get; private set; }
    public bool DiagramLastWasAttack { get; private set; }
    public bool DiagramTriggeredThisTurn { get; private set; }

    public int ContrastAttacksThisTurn { get; private set; }
    public int ContrastSkillsThisTurn { get; private set; }
    public bool ContrastPendingNextTurnReward { get; private set; }

    public static AristotleTabletVariant ParseVariant(string? payload) =>
        payload?.Trim().ToLowerInvariant() switch
        {
            "reference" => AristotleTabletVariant.Reference,
            "diagram" => AristotleTabletVariant.Diagram,
            "contrast" => AristotleTabletVariant.Contrast,
            _ => AristotleTabletVariant.None,
        };

    public static string EncodeVariant(AristotleTabletVariant variant) => variant switch
    {
        AristotleTabletVariant.Reference => "reference",
        AristotleTabletVariant.Diagram => "diagram",
        AristotleTabletVariant.Contrast => "contrast",
        _ => string.Empty,
    };

    public static AristotleCostTier ClassifyCost(int cost) => cost switch
    {
        <= 0 => AristotleCostTier.Zero,
        1 => AristotleCostTier.One,
        _ => AristotleCostTier.TwoPlus,
    };

    public void BeginCombat()
    {
        DiagramOpeningArranged = false;
        ContrastPendingNextTurnReward = false;
        BeginTurn();
    }

    public void BeginTurn()
    {
        LockedTierThisTurn = AristotleCostTier.None;
        RemainingTierCharges = 0;
        DiagramLastWasAttack = false;
        DiagramTriggeredThisTurn = false;
        ContrastAttacksThisTurn = 0;
        ContrastSkillsThisTurn = 0;
    }

    public bool CanDiscountReference(bool isEligibleType, bool costsX, int currentCost)
    {
        if (!isEligibleType || costsX || RemainingTierCharges <= 0)
            return false;
        if (LockedTierThisTurn is not (AristotleCostTier.One or AristotleCostTier.TwoPlus))
            return false;
        return ClassifyCost(currentCost) == LockedTierThisTurn;
    }

    public AristotleReferencePlayOutcome ObserveReferenceCardPlayed(
        bool isManual,
        bool isEligibleType,
        bool costsX,
        int costBeforeDiscount)
    {
        if (!isEligibleType || costsX)
            return AristotleReferencePlayOutcome.None;

        AristotleCostTier tier = ClassifyCost(costBeforeDiscount);

        if (LockedTierThisTurn == AristotleCostTier.None)
        {
            if (!isManual) return AristotleReferencePlayOutcome.None;
            LockedTierThisTurn = tier;
            RemainingTierCharges = ReferenceTierCharges;
            return AristotleReferencePlayOutcome.LockedTier;
        }

        if (RemainingTierCharges <= 0 || tier != LockedTierThisTurn)
            return AristotleReferencePlayOutcome.None;

        RemainingTierCharges--;
        return LockedTierThisTurn == AristotleCostTier.Zero
            ? AristotleReferencePlayOutcome.ZeroTierDrawAndStretch
            : AristotleReferencePlayOutcome.DiscountConsumed;
    }

    public bool TryClaimDiagramOpening()
    {
        if (DiagramOpeningArranged) return false;
        DiagramOpeningArranged = true;
        return true;
    }

    public bool ObserveDiagramCardPlayed(bool isAttack, bool isSkill)
    {
        if (isAttack)
        {
            DiagramLastWasAttack = true;
            return false;
        }
        if (isSkill)
        {
            bool triggered = DiagramLastWasAttack && !DiagramTriggeredThisTurn;
            DiagramLastWasAttack = false;
            if (triggered)
            {
                DiagramTriggeredThisTurn = true;
                return true;
            }
            return false;
        }
        DiagramLastWasAttack = false;
        return false;
    }

    public void ObserveContrastCardPlayed(bool isAttack, bool isSkill)
    {
        if (isAttack) ContrastAttacksThisTurn++;
        else if (isSkill) ContrastSkillsThisTurn++;
    }

    public bool EvaluateContrastEndTurn()
    {
        if (ContrastAttacksThisTurn >= 1 && ContrastAttacksThisTurn == ContrastSkillsThisTurn)
        {
            ContrastPendingNextTurnReward = true;
            return true;
        }
        return false;
    }

    public bool TryClaimContrastNextTurnReward()
    {
        if (!ContrastPendingNextTurnReward) return false;
        ContrastPendingNextTurnReward = false;
        return true;
    }
}
