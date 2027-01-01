namespace STS2Philosophers;

internal sealed class LeibnizTwinPocketWatchState
{
    public const int RequiredAttacks = 3;
    public const int RequiredSkills = 3;
    public const int CostReduction = 1;
    public const int PlatingReward = 4;

    public int AttacksPlayed { get; private set; }
    public int SkillsPlayed { get; private set; }

    public void BeginCombat()
    {
        AttacksPlayed = 0;
        SkillsPlayed = 0;
    }

    /// <summary>
    /// Records an Attack or Skill play. When both counters reach 3, resets both to 0 and returns true.
    /// </summary>
    public bool ObserveCardPlayed(bool isAttack, bool isSkill)
    {
        if (isAttack && AttacksPlayed < RequiredAttacks) AttacksPlayed++;
        else if (isSkill && SkillsPlayed < RequiredSkills) SkillsPlayed++;
        else return false;

        if (AttacksPlayed >= RequiredAttacks && SkillsPlayed >= RequiredSkills)
        {
            AttacksPlayed = 0;
            SkillsPlayed = 0;
            return true;
        }
        return false;
    }

    internal LeibnizTwinPocketWatchState Copy() => (LeibnizTwinPocketWatchState)MemberwiseClone();
}
