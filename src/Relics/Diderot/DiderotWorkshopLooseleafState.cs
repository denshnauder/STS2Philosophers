namespace STS2Philosophers;

/// <summary>
/// State for 【工坊散页】 (DiderotWorkshopLooseleaf):
/// At each Merchant, you may pay 15 Gold to permanently upgrade 1 Common card in your deck;
/// in combat, for every 3 upgraded Common cards in your deck, gain 2 Plating and 2 Vigor at the start of each turn.
/// </summary>
internal sealed class DiderotWorkshopLooseleafState
{
    public const decimal ShopUpgradeCost = 15m;
    public const int UpgradedCommonsPerStack = 3;
    public const decimal PlatingPerStack = 2m;
    public const decimal VigorPerStack = 2m;

    public bool TurnStartClaimed { get; private set; }

    public void BeginCombat() => TurnStartClaimed = false;
    public void BeginTurn() => TurnStartClaimed = false;
    public void EndCombat() => TurnStartClaimed = false;

    public bool TryClaimTurnStart()
    {
        if (TurnStartClaimed) return false;
        TurnStartClaimed = true;
        return true;
    }

    public static (decimal Plating, decimal Vigor) ComputeTurnStartBonus(int upgradedCommonCount)
    {
        int stacks = Math.Max(0, upgradedCommonCount) / UpgradedCommonsPerStack;
        return (stacks * PlatingPerStack, stacks * VigorPerStack);
    }

    internal DiderotWorkshopLooseleafState Copy() => (DiderotWorkshopLooseleafState)MemberwiseClone();
}
