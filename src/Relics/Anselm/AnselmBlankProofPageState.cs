namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【空白证页】 (AnselmBlankProofPage):
/// At the start of each combat, gain 1 Energy, 1 Buffer,
/// and choose 1 of 3 random Rare cards to add to your hand costing 0 for this combat.
/// </summary>
internal sealed class AnselmBlankProofPageState
{
    public const decimal OpeningEnergy = 1m;
    public const decimal OpeningBuffer = 1m;
    public const int RareOfferCount = 3;

    public bool CombatStartClaimed { get; private set; }

    public void BeginCombat() => CombatStartClaimed = false;

    public bool TryClaimCombatStart()
    {
        if (CombatStartClaimed) return false;
        CombatStartClaimed = true;
        return true;
    }

    internal AnselmBlankProofPageState Copy() => (AnselmBlankProofPageState)MemberwiseClone();
}
