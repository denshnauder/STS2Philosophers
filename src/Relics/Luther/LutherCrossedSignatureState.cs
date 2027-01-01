namespace STS2Philosophers;

internal sealed class LutherCrossedSignatureState
{
    internal LutherCrossedSignatureState CopyForRelic() => (LutherCrossedSignatureState)MemberwiseClone();

    public const int EnergyReward = 1;
    public const int DrawReward = 1;

    public bool TurnStartResolved { get; private set; }

    public void BeginCombat() => TurnStartResolved = false;

    public void BeginTurn() => TurnStartResolved = false;

    public bool TryClaimTurnStart()
    {
        if (TurnStartResolved) return false;
        TurnStartResolved = true;
        return true;
    }
}
