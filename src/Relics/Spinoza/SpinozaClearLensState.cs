namespace STS2Philosophers;

internal sealed class SpinozaClearLensState
{
    internal SpinozaClearLensState CopyForRelic() => (SpinozaClearLensState)MemberwiseClone();

    public const int EnergyReward = 1;
    public const int DrawReward = 2;
    public const int BlockReward = 8;

    public bool TurnStartResolved { get; private set; }
    public bool UpgradedCardRewardClaimed { get; private set; }

    public void BeginCombat()
    {
        TurnStartResolved = false;
        UpgradedCardRewardClaimed = false;
    }

    public void BeginTurn()
    {
        TurnStartResolved = false;
        UpgradedCardRewardClaimed = false;
    }

    public bool TryClaimTurnStart()
    {
        if (TurnStartResolved) return false;
        TurnStartResolved = true;
        return true;
    }

    public bool TryClaimFirstUpgradedCardPlay(bool isUpgraded)
    {
        if (!isUpgraded || UpgradedCardRewardClaimed) return false;
        UpgradedCardRewardClaimed = true;
        return true;
    }
}
