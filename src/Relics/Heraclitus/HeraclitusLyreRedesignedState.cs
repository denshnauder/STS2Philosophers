using MegaCrit.Sts2.Core.Entities.Cards;

namespace STS2Philosophers;

internal sealed class HeraclitusLyreRedesignedState
{
    internal HeraclitusLyreRedesignedState CopyForRelic() => (HeraclitusLyreRedesignedState)MemberwiseClone();

    public const int DrawReward = 2;
    public const int VigorReward = 4;

    public bool HasFirstDrawn { get; private set; }
    public CardType FirstDrawnType { get; private set; }
    public bool FirstPlayObserved { get; private set; }

    public void BeginCombat()
    {
        HasFirstDrawn = false;
        FirstDrawnType = CardType.None;
        FirstPlayObserved = false;
    }

    public void BeginTurn()
    {
        HasFirstDrawn = false;
        FirstDrawnType = CardType.None;
        FirstPlayObserved = false;
    }

    public bool TryMarkFirstDrawn(CardType cardType)
    {
        if (HasFirstDrawn) return false;
        HasFirstDrawn = true;
        FirstDrawnType = cardType;
        return true;
    }

    /// <summary>
    /// Observes the first card played this turn. Returns true iff a first-drawn card was marked
    /// and this first played card has a different CardType from it.
    /// </summary>
    public bool ObserveFirstCardPlayed(CardType playedType)
    {
        if (FirstPlayObserved) return false;
        FirstPlayObserved = true;
        return HasFirstDrawn && playedType != FirstDrawnType;
    }
}
