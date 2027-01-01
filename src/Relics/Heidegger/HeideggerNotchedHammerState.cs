namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【缺齿的锤子】 (HeideggerNotchedHammer):
/// - First Skill played each turn sets the highest-cost card in hand to 0 cost this turn.
/// - Whenever you draw an Unplayable card, immediately Exhaust it, gain 12 Block,
///   and deal 12 damage to ALL enemies.
/// </summary>
internal sealed class HeideggerNotchedHammerState
{
    internal HeideggerNotchedHammerState CopyForRelic() => (HeideggerNotchedHammerState)MemberwiseClone();

    public const decimal UnplayableDrawBlock = 12m;
    public const decimal UnplayableDrawDamage = 12m;

    public bool FirstSkillTriggeredThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        FirstSkillTriggeredThisTurn = false;
    }

    public bool TryClaimFirstSkill()
    {
        if (FirstSkillTriggeredThisTurn) return false;
        FirstSkillTriggeredThisTurn = true;
        return true;
    }
}
