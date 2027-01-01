namespace STS2Philosophers;

/// <summary>
/// Combat & shop state for 【改刻的价签】 (NietzscheRecarvedPriceTag):
/// All cards and relics in the Merchant cost 25% less;
/// once per turn in combat, the first time you play an Attack whose original cost is 0 or 1,
/// apply 1 Vulnerable to the target and gain 6 Vigor.
/// </summary>
internal sealed class NietzscheRecarvedPriceTagState
{
    public const decimal ShopPriceMultiplier = 0.75m;
    public const decimal VulnerableAmount = 1m;
    public const decimal VigorAmount = 6m;

    public bool TriggeredThisTurn { get; private set; }

    public void BeginCombat() => TriggeredThisTurn = false;
    public void BeginTurn() => TriggeredThisTurn = false;
    public void EndCombat() => TriggeredThisTurn = false;

    public static decimal DiscountPrice(decimal originalPrice) =>
        Math.Max(0m, Math.Floor(originalPrice * ShopPriceMultiplier));

    public bool TryClaimLowCostAttack(bool isAttack, bool costsX, int canonicalCost)
    {
        if (!isAttack || costsX || canonicalCost is < 0 or > 1 || TriggeredThisTurn)
            return false;

        TriggeredThisTurn = true;
        return true;
    }

    internal NietzscheRecarvedPriceTagState Copy() => (NietzscheRecarvedPriceTagState)MemberwiseClone();
}
