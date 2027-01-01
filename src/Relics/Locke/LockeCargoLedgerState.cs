namespace STS2Philosophers;

public enum LockeCargoLedgerVariant
{
    WitnessMemory = 0,
    ContinuousSignature = 1,
}

/// <summary>
/// Pure combat state for 【货箱签收簿】 (LockeCargoLedger):
/// - WitnessMemory (证人记忆): Draw 2 extra cards at combat start; whenever you shuffle,
///   choose up to 2 cards from your draw pile to add to hand and set their cost to 0 this turn.
/// - ContinuousSignature (连续签字): The first time each turn you play a card of the same
///   CardType as the last card you played on the previous turn, play it an extra time.
/// </summary>
internal sealed class LockeCargoLedgerState
{
    internal LockeCargoLedgerState CopyForRelic() => (LockeCargoLedgerState)MemberwiseClone();

    public const decimal WitnessOpeningDraw = 2m;
    public const int WitnessShuffleMaxSelect = 2;

    public bool WitnessOpeningClaimed { get; private set; }
    public int? LastCardTypePreviousTurn { get; private set; }
    public int? LastCardTypeCurrentTurn { get; private set; }
    public bool SignatureTriggeredThisTurn { get; private set; }

    public static LockeCargoLedgerVariant ParseVariant(string? payload) =>
        payload?.Trim().ToLowerInvariant() == "continuous_signature"
            ? LockeCargoLedgerVariant.ContinuousSignature
            : LockeCargoLedgerVariant.WitnessMemory;

    public static string EncodeVariant(LockeCargoLedgerVariant variant) =>
        variant == LockeCargoLedgerVariant.ContinuousSignature
            ? "continuous_signature"
            : "witness_memory";

    public void BeginCombat()
    {
        WitnessOpeningClaimed = false;
        LastCardTypePreviousTurn = null;
        LastCardTypeCurrentTurn = null;
        SignatureTriggeredThisTurn = false;
    }

    public void BeginTurn()
    {
        LastCardTypePreviousTurn = LastCardTypeCurrentTurn;
        LastCardTypeCurrentTurn = null;
        SignatureTriggeredThisTurn = false;
    }

    public bool TryClaimWitnessOpening()
    {
        if (WitnessOpeningClaimed) return false;
        WitnessOpeningClaimed = true;
        return true;
    }

    public bool ObserveSignatureCardPlayed(int cardTypeValue)
    {
        LastCardTypeCurrentTurn = cardTypeValue;
        if (SignatureTriggeredThisTurn || LastCardTypePreviousTurn is not { } prevType)
            return false;
        if (prevType != cardTypeValue)
            return false;
        SignatureTriggeredThisTurn = true;
        return true;
    }
}
