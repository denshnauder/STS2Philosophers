namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【双面证词】 (RicoeurDoubleTestimony):
/// - First Attack played each turn pulls 1 Skill from draw pile to hand with -1 cost this turn.
/// - First Skill played each turn pulls 1 Attack from draw pile to hand with -1 cost this turn.
/// </summary>
internal sealed class RicoeurDoubleTestimonyState
{
    internal RicoeurDoubleTestimonyState CopyForRelic() => (RicoeurDoubleTestimonyState)MemberwiseClone();

    public const decimal PulledCardCostDiscount = 1m;

    public bool FirstAttackUsedThisTurn { get; private set; }
    public bool FirstSkillUsedThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        FirstAttackUsedThisTurn = false;
        FirstSkillUsedThisTurn = false;
    }

    public bool TryClaimFirstAttack()
    {
        if (FirstAttackUsedThisTurn) return false;
        FirstAttackUsedThisTurn = true;
        return true;
    }

    public bool TryClaimFirstSkill()
    {
        if (FirstSkillUsedThisTurn) return false;
        FirstSkillUsedThisTurn = true;
        return true;
    }
}
