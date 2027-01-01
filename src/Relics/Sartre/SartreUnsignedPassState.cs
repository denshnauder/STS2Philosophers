using MegaCrit.Sts2.Core.Entities.Cards;

namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【未署名的通行证】 (SartreUnsignedPass):
/// At the start of each turn, you may declare either Attacks or Skills banned this turn;
/// if you keep your vow, at end of turn return 2 cards from discard to hand with Retain this turn
/// and gain 1 Buffer (up to 3 times per combat).
/// </summary>
internal sealed class SartreUnsignedPassState
{
    public const int MaxRewardsPerCombat = 3;
    public const int ReturnDiscardCount = 2;
    public const decimal RewardBuffer = 1m;

    public int RewardsClaimedThisCombat { get; private set; }
    public bool DeclarationCheckedThisTurn { get; private set; }
    public CardType? BannedTypeThisTurn { get; private set; }
    public bool VowBrokenThisTurn { get; private set; }
    public bool EndOfTurnClaimedThisTurn { get; private set; }

    public void BeginCombat()
    {
        RewardsClaimedThisCombat = 0;
        BeginTurn();
    }

    public void BeginTurn()
    {
        DeclarationCheckedThisTurn = false;
        BannedTypeThisTurn = null;
        VowBrokenThisTurn = false;
        EndOfTurnClaimedThisTurn = false;
    }

    public bool TryBeginDeclaration()
    {
        if (DeclarationCheckedThisTurn || RewardsClaimedThisCombat >= MaxRewardsPerCombat)
            return false;
        DeclarationCheckedThisTurn = true;
        return true;
    }

    public void DeclareBan(CardType bannedType)
    {
        if (bannedType is CardType.Attack or CardType.Skill)
            BannedTypeThisTurn = bannedType;
    }

    public bool IsCardTypeBanned(CardType type) => BannedTypeThisTurn == type;

    public void ObserveCardPlayed(CardType type)
    {
        if (BannedTypeThisTurn == type)
            VowBrokenThisTurn = true;
    }

    public bool TryClaimEndOfTurnReward()
    {
        if (EndOfTurnClaimedThisTurn || BannedTypeThisTurn is null || VowBrokenThisTurn
            || RewardsClaimedThisCombat >= MaxRewardsPerCombat)
            return false;
        EndOfTurnClaimedThisTurn = true;
        RewardsClaimedThisCombat++;
        return true;
    }

    internal SartreUnsignedPassState Copy() => (SartreUnsignedPassState)MemberwiseClone();
}
