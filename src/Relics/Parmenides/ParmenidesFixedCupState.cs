namespace STS2Philosophers;

internal sealed class ParmenidesFixedCupState
{
    public const int CombatStartArtifact = 2;
    public const int CombatStartBuffer = 1;
    public const int MaxRetainedBlock = 15;

    public bool CombatStartClaimed { get; private set; }
    public int PendingRetainedBlock { get; private set; }

    public void BeginCombat()
    {
        CombatStartClaimed = false;
        PendingRetainedBlock = 0;
    }

    public bool TryClaimCombatStart()
    {
        if (CombatStartClaimed) return false;
        CombatStartClaimed = true;
        return true;
    }

    public void CaptureBlockBeforeClear(int currentBlock)
    {
        PendingRetainedBlock = Math.Clamp(currentBlock, 0, MaxRetainedBlock);
    }

    public bool TryConsumeRetainedBlock(out int block)
    {
        block = PendingRetainedBlock;
        PendingRetainedBlock = 0;
        return block > 0;
    }

    internal ParmenidesFixedCupState Copy() => (ParmenidesFixedCupState)MemberwiseClone();
}
