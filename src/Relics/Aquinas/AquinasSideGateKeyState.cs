namespace STS2Philosophers;

internal enum AquinasSideGateKeyVariant
{
    PublicRevision,
    OneTimeException,
}

internal sealed class AquinasSideGateKeyState
{
    internal AquinasSideGateKeyState CopyForRelic() => (AquinasSideGateKeyState)MemberwiseClone();

    public const int PublicSkillEnergy = 1;
    public const int PublicSkillDraw = 1;
    public const int OneTimeOpeningEnergy = 1;
    public const int OneTimeOpeningDraw = 2;
    public const int OneTimeMaxRetrievesPerCombat = 3;
    public const int OneTimeCostReduction = 1;

    public bool FirstSkillPlayedThisTurn { get; private set; }
    public bool OpeningRewardClaimed { get; private set; }
    public bool FirstAttackPlayedThisTurn { get; private set; }
    public int CombatRetrieveCount { get; private set; }

    public void BeginCombat()
    {
        FirstSkillPlayedThisTurn = false;
        OpeningRewardClaimed = false;
        FirstAttackPlayedThisTurn = false;
        CombatRetrieveCount = 0;
    }

    public void BeginTurn()
    {
        FirstSkillPlayedThisTurn = false;
        FirstAttackPlayedThisTurn = false;
    }

    public bool TryClaimFirstSkillThisTurn(bool isSkill)
    {
        if (!isSkill || FirstSkillPlayedThisTurn) return false;
        FirstSkillPlayedThisTurn = true;
        return true;
    }

    public bool TryClaimOneTimeOpening()
    {
        if (OpeningRewardClaimed) return false;
        OpeningRewardClaimed = true;
        return true;
    }

    public bool TryClaimFirstAttackForRetrieve(bool isAttack)
    {
        if (!isAttack || FirstAttackPlayedThisTurn || CombatRetrieveCount >= OneTimeMaxRetrievesPerCombat)
            return false;
        FirstAttackPlayedThisTurn = true;
        return true;
    }

    public bool TryRecordRetrieve()
    {
        if (CombatRetrieveCount >= OneTimeMaxRetrievesPerCombat) return false;
        CombatRetrieveCount++;
        return true;
    }

    public static AquinasSideGateKeyVariant ParseVariant(string? payload) =>
        string.Equals(payload, "one_time", StringComparison.OrdinalIgnoreCase)
            ? AquinasSideGateKeyVariant.OneTimeException
            : AquinasSideGateKeyVariant.PublicRevision;

    public static string EncodeVariant(AquinasSideGateKeyVariant variant) =>
        variant == AquinasSideGateKeyVariant.OneTimeException ? "one_time" : "public_revision";
}
