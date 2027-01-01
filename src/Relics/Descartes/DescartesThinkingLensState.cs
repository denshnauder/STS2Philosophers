namespace STS2Philosophers;

public enum DescartesLensVariant
{
    None = 0,
    Empirical = 1,
    Legislation = 2,
    Intuition = 3,
    Subtlety = 4,
}

internal enum DescartesEmpiricalOutcome
{
    None,
    SkillDiscountConsumed,
    AttackDiscountAndDraw,
}

/// <summary>
/// Pure combat state for the four redesigned variants of 【沉思镜】 (DescartesThinkingLens):
/// - Empirical (审实): Turn start check living enemy attack intent -> Attacking: 1st Skill -1 cost;
///   Otherwise: 1st Attack -1 cost and draw 1.
/// - Legislation (立法): Combat start gain 3 Plating; first time each turn playing 2 consecutive
///   same-cost cards, gain 4 Stretch and 4 Vigor.
/// - Intuition (直观): Before hand draw, look at top 2 cards of draw pile and optionally put 1 on bottom;
///   at end of turn (BeforeFlush), optionally Retain 1 hand card.
/// - Subtlety (察微): First time each turn you Discard or Exhaust a card, gain 2 Energy, draw 1 card,
///   and add 1 Ethereal Status card (Dazed) into your discard pile.
/// </summary>
internal sealed class DescartesThinkingLensState
{
    internal DescartesThinkingLensState CopyForRelic() => (DescartesThinkingLensState)MemberwiseClone();

    public const decimal LegislationOpeningPlating = 3m;
    public const decimal LegislationStretch = 4m;
    public const decimal LegislationVigor = 4m;
    public const decimal SubtletyEnergy = 2m;
    public const decimal SubtletyDraw = 1m;

    public bool EmpiricalIntentSampled { get; private set; }
    public bool EnemyIntendsAttackThisTurn { get; private set; }
    public bool EmpiricalFirstCardUsed { get; private set; }

    public bool LegislationOpeningClaimed { get; private set; }
    public bool LegislationTriggeredThisTurn { get; private set; }
    public int? LastPlayedCostThisTurn { get; private set; }

    public bool IntuitionTopCheckedThisTurn { get; private set; }
    public bool IntuitionRetainCheckedThisTurn { get; private set; }

    public bool SubtletyTriggeredThisTurn { get; private set; }

    public static DescartesLensVariant ParseVariant(string? payload) =>
        payload?.Trim().ToLowerInvariant() switch
        {
            "empirical" => DescartesLensVariant.Empirical,
            "legislation" => DescartesLensVariant.Legislation,
            "intuition" => DescartesLensVariant.Intuition,
            "subtlety" => DescartesLensVariant.Subtlety,
            _ => DescartesLensVariant.None,
        };

    public static string EncodeVariant(DescartesLensVariant variant) => variant switch
    {
        DescartesLensVariant.Empirical => "empirical",
        DescartesLensVariant.Legislation => "legislation",
        DescartesLensVariant.Intuition => "intuition",
        DescartesLensVariant.Subtlety => "subtlety",
        _ => string.Empty,
    };

    public void BeginCombat()
    {
        LegislationOpeningClaimed = false;
        BeginTurn();
    }

    public void BeginTurn()
    {
        EmpiricalIntentSampled = false;
        EnemyIntendsAttackThisTurn = false;
        EmpiricalFirstCardUsed = false;
        LegislationTriggeredThisTurn = false;
        LastPlayedCostThisTurn = null;
        IntuitionTopCheckedThisTurn = false;
        IntuitionRetainCheckedThisTurn = false;
        SubtletyTriggeredThisTurn = false;
    }

    public void SampleEmpiricalIntent(bool anyLivingEnemyIntendsAttack)
    {
        EmpiricalIntentSampled = true;
        EnemyIntendsAttackThisTurn = anyLivingEnemyIntendsAttack;
    }

    public bool CanDiscountEmpirical(bool isSkill, bool isAttack, bool costsX)
    {
        if (!EmpiricalIntentSampled || EmpiricalFirstCardUsed || costsX)
            return false;
        return EnemyIntendsAttackThisTurn ? isSkill : isAttack;
    }

    public DescartesEmpiricalOutcome TryConsumeEmpirical(bool isSkill, bool isAttack)
    {
        if (!EmpiricalIntentSampled || EmpiricalFirstCardUsed)
            return DescartesEmpiricalOutcome.None;

        if (EnemyIntendsAttackThisTurn)
        {
            if (!isSkill) return DescartesEmpiricalOutcome.None;
            EmpiricalFirstCardUsed = true;
            return DescartesEmpiricalOutcome.SkillDiscountConsumed;
        }

        if (!isAttack) return DescartesEmpiricalOutcome.None;
        EmpiricalFirstCardUsed = true;
        return DescartesEmpiricalOutcome.AttackDiscountAndDraw;
    }

    public bool TryClaimLegislationOpening()
    {
        if (LegislationOpeningClaimed) return false;
        LegislationOpeningClaimed = true;
        return true;
    }

    public bool ObserveLegislationCardPlayed(int effectiveCost)
    {
        if (effectiveCost < 0)
        {
            LastPlayedCostThisTurn = null;
            return false;
        }

        bool matched = !LegislationTriggeredThisTurn && LastPlayedCostThisTurn == effectiveCost;
        LastPlayedCostThisTurn = effectiveCost;
        if (matched)
        {
            LegislationTriggeredThisTurn = true;
            return true;
        }
        return false;
    }

    public bool TryClaimIntuitionTopCheck()
    {
        if (IntuitionTopCheckedThisTurn) return false;
        IntuitionTopCheckedThisTurn = true;
        return true;
    }

    public bool TryClaimIntuitionRetain()
    {
        if (IntuitionRetainCheckedThisTurn) return false;
        IntuitionRetainCheckedThisTurn = true;
        return true;
    }

    public bool TryClaimSubtletyDiscardOrExhaust()
    {
        if (SubtletyTriggeredThisTurn) return false;
        SubtletyTriggeredThisTurn = true;
        return true;
    }
}
