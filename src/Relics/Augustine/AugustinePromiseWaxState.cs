using System.Text.Json;

namespace STS2Philosophers;

internal sealed class AugustinePromiseWaxState
{
    internal AugustinePromiseWaxState CopyForRelic() => (AugustinePromiseWaxState)MemberwiseClone();

    public const int BlockReward = 12;
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public bool CombatOpened { get; set; }
    public bool SealedPendingReturn { get; set; }
    public bool ReturnedToHand { get; set; }
    public int SealedOnTurnNumber { get; set; }
    public int ReturnedOnTurnNumber { get; set; }
    public string? SealedCardId { get; set; }
    public int SealedCardUpgradeLevel { get; set; }

    public void Reset()
    {
        Version = CurrentVersion;
        CombatOpened = false;
        SealedPendingReturn = false;
        ReturnedToHand = false;
        SealedOnTurnNumber = 0;
        ReturnedOnTurnNumber = 0;
        SealedCardId = null;
        SealedCardUpgradeLevel = 0;
    }

    public bool TryMarkSealed(int turnNumber, string cardId, int upgradeLevel)
    {
        if (CombatOpened || string.IsNullOrWhiteSpace(cardId)) return false;
        CombatOpened = true;
        SealedPendingReturn = true;
        ReturnedToHand = false;
        SealedOnTurnNumber = Math.Max(1, turnNumber);
        SealedCardId = cardId;
        SealedCardUpgradeLevel = Math.Max(0, upgradeLevel);
        return true;
    }

    public bool TryMarkOpenedWithoutSeal(int turnNumber)
    {
        if (CombatOpened) return false;
        CombatOpened = true;
        SealedPendingReturn = false;
        ReturnedToHand = false;
        SealedOnTurnNumber = Math.Max(1, turnNumber);
        SealedCardId = null;
        SealedCardUpgradeLevel = 0;
        return true;
    }

    public bool ShouldReturnOnTurn(int turnNumber) =>
        CombatOpened && SealedPendingReturn && !ReturnedToHand
        && turnNumber > SealedOnTurnNumber;

    public bool TryMarkReturned(int turnNumber)
    {
        if (!ShouldReturnOnTurn(turnNumber)) return false;
        SealedPendingReturn = false;
        ReturnedToHand = true;
        ReturnedOnTurnNumber = turnNumber;
        return true;
    }

    public bool IsReturnedCardFreeOnTurn(int turnNumber) =>
        ReturnedToHand && ReturnedOnTurnNumber > 0 && turnNumber == ReturnedOnTurnNumber;

    public string Encode() => JsonSerializer.Serialize(this);

    public static bool TryDecode(string? payload, out AugustinePromiseWaxState state)
    {
        state = new AugustinePromiseWaxState();
        if (string.IsNullOrWhiteSpace(payload)) return true;
        try
        {
            var decoded = JsonSerializer.Deserialize<AugustinePromiseWaxState>(payload);
            if (decoded is null || decoded.Version != CurrentVersion) return false;
            if (decoded.SealedPendingReturn && string.IsNullOrWhiteSpace(decoded.SealedCardId)) return false;
            if (decoded.SealedPendingReturn && decoded.ReturnedToHand) return false;
            state = decoded;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
