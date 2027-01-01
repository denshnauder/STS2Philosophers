namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【重印的登记表】 (ButlerReprintedRegistry):
/// At the start of each turn, choose 1 card in hand to rewrite its category and reduce its cost by 1 this turn:
/// - Attack: also gain 10 Block when played.
/// - Skill: also deal 12 damage to ALL enemies when played.
/// - Power: also gain 1 Energy and draw 2 cards when played.
/// </summary>
internal sealed class ButlerReprintedRegistryState
{
    internal ButlerReprintedRegistryState CopyForRelic() => (ButlerReprintedRegistryState)MemberwiseClone();

    public const decimal CostDiscount = 1m;
    public const decimal AttackBonusBlock = 10m;
    public const decimal SkillBonusDamage = 12m;
    public const decimal PowerBonusEnergy = 1m;
    public const decimal PowerBonusDraw = 2m;

    public bool SelectionClaimedThisTurn { get; private set; }
    public bool PlayBonusTriggeredThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        SelectionClaimedThisTurn = false;
        PlayBonusTriggeredThisTurn = false;
    }

    public bool TryClaimSelection()
    {
        if (SelectionClaimedThisTurn) return false;
        SelectionClaimedThisTurn = true;
        return true;
    }

    public bool TryClaimPlayBonus()
    {
        if (PlayBonusTriggeredThisTurn) return false;
        PlayBonusTriggeredThisTurn = true;
        return true;
    }
}
