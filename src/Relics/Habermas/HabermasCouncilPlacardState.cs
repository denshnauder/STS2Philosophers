namespace STS2Philosophers;

/// <summary>
/// Combat state for 【议事席签】 (HabermasCouncilPlacard):
/// At the start of each combat, choose 1 of 3 random Rare cards to add to hand (0 cost this turn);
/// each turn, whenever you play a card type (Attack, Skill, or Power) not yet played this turn,
/// heal 2 HP and gain 6 Block.
/// </summary>
internal sealed class HabermasCouncilPlacardState
{
    public const decimal HealAmount = 2m;
    public const decimal BlockAmount = 6m;

    private HashSet<int> _seenTypesThisTurn = [];
    public bool CombatStartClaimed { get; private set; }

    public void BeginCombat()
    {
        CombatStartClaimed = false;
        _seenTypesThisTurn.Clear();
    }

    public void BeginTurn()
    {
        _seenTypesThisTurn.Clear();
    }

    public void EndCombat()
    {
        CombatStartClaimed = false;
        _seenTypesThisTurn.Clear();
    }

    public bool TryClaimCombatStart()
    {
        if (CombatStartClaimed) return false;
        CombatStartClaimed = true;
        return true;
    }

    public bool TryClaimCardType(int cardTypeKey) => _seenTypesThisTurn.Add(cardTypeKey);

    internal HabermasCouncilPlacardState Copy()
    {
        var copy = (HabermasCouncilPlacardState)MemberwiseClone();
        copy._seenTypesThisTurn = new(_seenTypesThisTurn, _seenTypesThisTurn.Comparer);
        return copy;
    }
}
