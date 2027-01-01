namespace STS2Philosophers;

internal sealed class MarcusCampaignJournalState
{
    internal MarcusCampaignJournalState CopyForRelic() => (MarcusCampaignJournalState)MemberwiseClone();

    public const int BlockReward = 6;
    public const int EnergyReward = 1;
    public const int DrawReward = 1;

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
