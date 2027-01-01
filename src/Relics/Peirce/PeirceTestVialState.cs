using MegaCrit.Sts2.Core.Entities.Cards;

namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【待验样瓶】 (PeirceTestVial):
/// First time each turn you play 2 consecutive cards of the same CardType,
/// retrieve 1 card from draw pile into hand and upgrade it for this combat.
/// </summary>
internal sealed class PeirceTestVialState
{
    public bool TriggeredThisTurn { get; private set; }
    public CardType? LastCardTypeThisTurn { get; private set; }

    public void BeginCombat()
    {
        BeginTurn();
    }

    public void BeginTurn()
    {
        TriggeredThisTurn = false;
        LastCardTypeThisTurn = null;
    }

    public bool ObserveCardPlayed(CardType type)
    {
        bool matched = !TriggeredThisTurn && LastCardTypeThisTurn == type;
        LastCardTypeThisTurn = type;
        if (matched)
        {
            TriggeredThisTurn = true;
            return true;
        }
        return false;
    }

    internal PeirceTestVialState Copy() => (PeirceTestVialState)MemberwiseClone();
}
