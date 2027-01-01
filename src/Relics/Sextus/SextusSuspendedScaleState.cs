namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【悬衡】 (SextusSuspendedScale):
/// First time each turn you play an Attack, gain Stretch equal to its base cost * 4.
/// First time each turn you play a Skill, gain Vigor equal to its base cost * 4.
/// </summary>
internal sealed class SextusSuspendedScaleState
{
    public const int CostMultiplier = 4;

    public bool FirstAttackClaimedThisTurn { get; private set; }
    public bool FirstSkillClaimedThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        FirstAttackClaimedThisTurn = false;
        FirstSkillClaimedThisTurn = false;
    }

    public bool TryClaimFirstAttack()
    {
        if (FirstAttackClaimedThisTurn) return false;
        FirstAttackClaimedThisTurn = true;
        return true;
    }

    public bool TryClaimFirstSkill()
    {
        if (FirstSkillClaimedThisTurn) return false;
        FirstSkillClaimedThisTurn = true;
        return true;
    }

    public static decimal ComputeBonus(int baseCost) =>
        baseCost > 0 ? baseCost * CostMultiplier : 0m;

    internal SextusSuspendedScaleState Copy() => (SextusSuspendedScaleState)MemberwiseClone();
}
