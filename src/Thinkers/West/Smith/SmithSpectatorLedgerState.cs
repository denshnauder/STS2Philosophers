using MegaCrit.Sts2.Core.Models;

namespace STS2Philosophers;

public enum SmithLedgerVariant
{
    Sympathy = 0, // 同感 (Act 1 Page B / Act 2 Page B)
    Exchange = 1, // 交换 (Act 2 Page C)
}

internal struct SmithSpectatorLedgerState
{
    public const int SympathyBlockReward = 6;
    public const int SympathyDrawReward = 1;

    private CardModel? _zeroCostCard;

    public int LastExchangeTurn { get; private set; }

    public void BeginCombat()
    {
        LastExchangeTurn = 0;
        _zeroCostCard = null;
    }

    public bool CanTriggerExchange(int turnNumber) =>
        turnNumber > 0 && turnNumber != LastExchangeTurn;

    public bool TryTriggerExchange(int turnNumber)
    {
        if (!CanTriggerExchange(turnNumber)) return false;
        LastExchangeTurn = turnNumber;
        _zeroCostCard = null;
        return true;
    }

    public void SetZeroCostCard(int turnNumber, CardModel card)
    {
        if (turnNumber <= 0 || turnNumber != LastExchangeTurn) return;
        _zeroCostCard = card;
    }

    public void ClearTurnDiscount()
    {
        _zeroCostCard = null;
    }

    public bool IsZeroCostForTurn(int turnNumber, CardModel card) =>
        turnNumber > 0
        && turnNumber == LastExchangeTurn
        && _zeroCostCard is not null
        && ReferenceEquals(_zeroCostCard, card);

    public void RestoreLastExchangeTurn(int turnNumber)
    {
        LastExchangeTurn = Math.Max(0, turnNumber);
    }

    public void EndCombat()
    {
        BeginCombat();
    }
}
