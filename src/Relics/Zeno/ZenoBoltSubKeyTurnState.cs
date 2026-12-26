using System.Globalization;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace STS2Philosophers;

/// <summary>
/// Per-turn combat state for ZenoBoltSubKey (【门闩副匙】).
/// First manual card played each turn establishes FirstCardType.
/// The first subsequent manual card of the same CardType in the same turn triggers:
/// return that exact card from DiscardPile to Hand, set its energy cost to 0 for this turn,
/// and grant 6 Block (once per turn, preventing same-name substitutes via per-instance key).
/// </summary>
internal sealed class ZenoBoltSubKeyTurnState
{
    public const int BlockReward = 6;
    private const string Prefix = "ZENO_BOLT_SUB_KEY_V1";

    private static readonly ConditionalWeakTable<CardModel, string> InstanceKeys = new();
    private static long _nextInstanceId;

    public int TurnNumber { get; private set; }
    public bool HasFirstCard { get; private set; }
    public CardType FirstCardType { get; private set; }
    public bool TriggeredThisTurn { get; private set; }
    public CardModel? ReturnedCard { get; private set; }
    public string ReturnedCardId { get; private set; } = string.Empty;
    public string ReturnedCardInstanceKey { get; private set; } = string.Empty;

    public static string GetInstanceKey(CardModel card) =>
        InstanceKeys.GetValue(card, static _ => Interlocked.Increment(ref _nextInstanceId).ToString(CultureInfo.InvariantCulture));

    public void ResetForTurn(int turnNumber)
    {
        TurnNumber = turnNumber;
        HasFirstCard = false;
        FirstCardType = CardType.None;
        TriggeredThisTurn = false;
        ReturnedCard = null;
        ReturnedCardId = string.Empty;
        ReturnedCardInstanceKey = string.Empty;
    }

    public bool WouldTrigger(int turnNumber, CardModel card) =>
        turnNumber > 0 && TurnNumber == turnNumber && HasFirstCard && !TriggeredThisTurn && card.Type == FirstCardType;

    public bool Observe(int turnNumber, CardModel card)
    {
        if (turnNumber <= 0) return false;
        if (TurnNumber != turnNumber)
            ResetForTurn(turnNumber);
        if (!HasFirstCard)
        {
            HasFirstCard = true;
            FirstCardType = card.Type;
            return false;
        }
        if (TriggeredThisTurn) return false;
        if (card.Type != FirstCardType) return false;
        TriggeredThisTurn = true;
        return true;
    }

    public void MarkReturned(CardModel? card)
    {
        ReturnedCard = card;
        ReturnedCardId = card?.Id.ToString() ?? string.Empty;
        ReturnedCardInstanceKey = card is not null ? GetInstanceKey(card) : string.Empty;
    }

    public bool IsZeroCostForTurn(int turnNumber, CardModel card)
    {
        if (turnNumber <= 0 || TurnNumber != turnNumber || !TriggeredThisTurn) return false;
        if (ReturnedCard is not null)
            return ReferenceEquals(ReturnedCard, card);
        if (ReturnedCardId.Length == 0 || ReturnedCardInstanceKey.Length == 0) return false;
        return string.Equals(card.Id.ToString(), ReturnedCardId, StringComparison.Ordinal)
            && string.Equals(GetInstanceKey(card), ReturnedCardInstanceKey, StringComparison.Ordinal);
    }

    public string Encode()
    {
        if (TurnNumber <= 0 || !HasFirstCard) return string.Empty;
        return string.Create(CultureInfo.InvariantCulture,
            $"{Prefix}|{TurnNumber}|{(int)FirstCardType}|{(TriggeredThisTurn ? 1 : 0)}|{ReturnedCardId}|{ReturnedCardInstanceKey}");
    }

    public static bool TryRestore(string? payload, out ZenoBoltSubKeyTurnState? state)
    {
        state = null;
        if (string.IsNullOrEmpty(payload)) return true;
        string[] parts = payload.Split('|');
        if (parts.Length != 6 || parts[0] != Prefix) return false;
        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int turn) || turn <= 0) return false;
        if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int typeInt)
            || !Enum.IsDefined(typeof(CardType), typeInt)) return false;
        if (parts[3] is not ("0" or "1")) return false;
        bool triggered = parts[3] == "1";
        state = new ZenoBoltSubKeyTurnState
        {
            TurnNumber = turn,
            HasFirstCard = true,
            FirstCardType = (CardType)typeInt,
            TriggeredThisTurn = triggered,
            ReturnedCardId = parts[4],
            ReturnedCardInstanceKey = parts[5],
        };
        return true;
    }
}
