namespace STS2Philosophers;

internal sealed class SpinozaGrindingFrameState
{
    internal SpinozaGrindingFrameState CopyForRelic() => (SpinozaGrindingFrameState)MemberwiseClone();

    public const int MaxTriggersPerCombat = 3;
    public const int StretchReward = 5;

    public int TriggersRemaining { get; private set; } = MaxTriggersPerCombat;

    public void BeginCombat()
    {
        TriggersRemaining = MaxTriggersPerCombat;
    }

    public bool TryConsumeTrigger()
    {
        if (TriggersRemaining <= 0) return false;
        TriggersRemaining--;
        return true;
    }
}
