using MegaCrit.Sts2.Core.Models;

namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【试行章程】 (DeweyTrialCharter):
/// At the end of each turn, upgrade the last non-Exhaust card you played this turn for this combat
/// and place it on top of your draw pile; the first time you play that card next turn,
/// gain 1 Energy and draw 1 card.
/// </summary>
internal sealed class DeweyTrialCharterState
{
    public const decimal BonusEnergy = 1m;
    public const decimal BonusDraw = 1m;

    public CardModel? LastNonExhaustCardThisTurn { get; private set; }
    public CardModel? PendingNextTurnCard { get; private set; }
    public CardModel? ActiveTurnCard { get; private set; }
    public bool ActiveTurnBonusClaimed { get; private set; }
    public bool EndOfTurnProcessedThisTurn { get; private set; }

    public void BeginCombat()
    {
        LastNonExhaustCardThisTurn = null;
        PendingNextTurnCard = null;
        ActiveTurnCard = null;
        ActiveTurnBonusClaimed = false;
        EndOfTurnProcessedThisTurn = false;
    }

    public void BeginTurn()
    {
        ActiveTurnCard = PendingNextTurnCard;
        PendingNextTurnCard = null;
        ActiveTurnBonusClaimed = false;
        LastNonExhaustCardThisTurn = null;
        EndOfTurnProcessedThisTurn = false;
    }

    public bool ObserveCardPlayed(CardModel card, bool isExhaust)
    {
        bool grantBonus = false;
        if (ActiveTurnCard is not null && !ActiveTurnBonusClaimed && ReferenceEquals(card, ActiveTurnCard))
        {
            ActiveTurnBonusClaimed = true;
            grantBonus = true;
        }
        if (!isExhaust)
        {
            LastNonExhaustCardThisTurn = card;
        }
        return grantBonus;
    }

    public bool TryClaimEndOfTurnCard(out CardModel? card)
    {
        if (EndOfTurnProcessedThisTurn || LastNonExhaustCardThisTurn is null)
        {
            card = null;
            return false;
        }
        EndOfTurnProcessedThisTurn = true;
        card = LastNonExhaustCardThisTurn;
        PendingNextTurnCard = card;
        return true;
    }

    internal DeweyTrialCharterState Copy() => (DeweyTrialCharterState)MemberwiseClone();
}
