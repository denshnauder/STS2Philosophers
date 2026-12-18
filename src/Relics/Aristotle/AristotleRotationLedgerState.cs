using System.Globalization;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace STS2Philosophers;

public enum AristotleLedgerVariant
{
    SoleSeal = 0,
    Rotation = 1,
}

/// <summary>
/// Combat & turn state for AristotleRotationLedger (【轮值簿】).
/// - SoleSeal (独印): First Attack card played each turn deals +(CardsPlayedBeforeFirstAttack * 4) extra damage.
/// - Rotation (轮班): At turn end, place up to 1 hand card on top of DrawPile; if its CardType differs
///   from the previously placed card in this combat, draw +1 card at start of next turn, and on the first
///   qualifying trigger per combat permanently upgrade that card in the run deck (idempotent across reload).
/// </summary>
internal struct AristotleRotationLedgerState
{
    public const int SoleSealBonusPerPriorCard = 4;
    private const string Prefix = "ARISTOTLE_LEDGER_V1";

    public int CardsPlayedBeforeFirstAttack { get; private set; }
    public bool FirstAttackPlayedThisTurn { get; private set; }

    public bool HasLastPlaced { get; private set; }
    public CardType LastPlacedCardType { get; private set; }
    public bool PendingBonusDrawNextTurn { get; private set; }
    public bool UpgradedThisCombat { get; private set; }

    public void BeginCombat()
    {
        CardsPlayedBeforeFirstAttack = 0;
        FirstAttackPlayedThisTurn = false;
        HasLastPlaced = false;
        LastPlacedCardType = CardType.None;
        PendingBonusDrawNextTurn = false;
        UpgradedThisCombat = false;
    }

    public void BeginTurn()
    {
        CardsPlayedBeforeFirstAttack = 0;
        FirstAttackPlayedThisTurn = false;
    }

    public int CurrentFirstAttackBonusDamage() =>
        FirstAttackPlayedThisTurn ? 0 : CardsPlayedBeforeFirstAttack * SoleSealBonusPerPriorCard;

    public bool ObservePlayedCard(CardType type)
    {
        if (FirstAttackPlayedThisTurn) return false;
        if (type == CardType.Attack)
        {
            FirstAttackPlayedThisTurn = true;
            return CardsPlayedBeforeFirstAttack > 0;
        }
        CardsPlayedBeforeFirstAttack++;
        return false;
    }

    public bool ObserveRotationPlacement(CardType type, out bool shouldUpgradePermanently)
    {
        shouldUpgradePermanently = false;
        bool differentFromPrevious = HasLastPlaced && type != LastPlacedCardType;
        HasLastPlaced = true;
        LastPlacedCardType = type;
        if (!differentFromPrevious) return false;

        PendingBonusDrawNextTurn = true;
        if (!UpgradedThisCombat)
        {
            UpgradedThisCombat = true;
            shouldUpgradePermanently = true;
        }
        return true;
    }

    public bool TryClaimBonusDrawNextTurn()
    {
        if (!PendingBonusDrawNextTurn) return false;
        PendingBonusDrawNextTurn = false;
        return true;
    }

    public readonly string Encode() => string.Create(CultureInfo.InvariantCulture,
        $"{Prefix}|{CardsPlayedBeforeFirstAttack}|{(FirstAttackPlayedThisTurn ? 1 : 0)}|{(HasLastPlaced ? 1 : 0)}|{(int)LastPlacedCardType}|{(PendingBonusDrawNextTurn ? 1 : 0)}|{(UpgradedThisCombat ? 1 : 0)}");

    public static bool TryRestore(string? payload, out AristotleRotationLedgerState state)
    {
        state = default;
        if (string.IsNullOrEmpty(payload)) return true;
        string[] parts = payload.Split('|');
        if (parts.Length != 7 || parts[0] != Prefix) return false;
        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int prior) || prior < 0) return false;
        if (parts[2] is not ("0" or "1") || parts[3] is not ("0" or "1")
            || parts[5] is not ("0" or "1") || parts[6] is not ("0" or "1")) return false;
        if (!int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int typeInt)
            || !Enum.IsDefined(typeof(CardType), typeInt)) return false;
        state = new AristotleRotationLedgerState
        {
            CardsPlayedBeforeFirstAttack = prior,
            FirstAttackPlayedThisTurn = parts[2] == "1",
            HasLastPlaced = parts[3] == "1",
            LastPlacedCardType = (CardType)typeInt,
            PendingBonusDrawNextTurn = parts[5] == "1",
            UpgradedThisCombat = parts[6] == "1",
        };
        return true;
    }
}
