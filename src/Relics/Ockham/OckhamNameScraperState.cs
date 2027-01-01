namespace STS2Philosophers;

internal sealed class OckhamNameScraperState
{
    internal OckhamNameScraperState CopyForRelic() => (OckhamNameScraperState)MemberwiseClone();

    public const int MaxTrimCards = 3;
    public const int MaxTotalPileCards = 15;
    public const int TurnPlatingAmount = 5;
    public const int TurnVigorAmount = 6;

    private bool _trimmedThisCombat;
    private bool _rewardedThisTurn;

    public void BeginCombat()
    {
        _trimmedThisCombat = false;
        _rewardedThisTurn = false;
    }

    public void BeginTurn()
    {
        _rewardedThisTurn = false;
    }

    public bool TryClaimCombatStartTrim()
    {
        if (_trimmedThisCombat) return false;
        _trimmedThisCombat = true;
        return true;
    }

    public bool TryClaimTurnStartBonus(int totalPileCount)
    {
        if (_rewardedThisTurn || totalPileCount > MaxTotalPileCards)
            return false;
        _rewardedThisTurn = true;
        return true;
    }
}
