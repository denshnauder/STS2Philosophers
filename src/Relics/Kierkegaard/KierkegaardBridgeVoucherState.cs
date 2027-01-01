namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【渡桥押票】 (KierkegaardBridgeVoucher):
/// Before drawing cards at the start of each turn, you may wager whether the top card of your draw pile
/// is an Attack or non-Attack. If right, Upgrade it for this combat, set its cost to 0 this turn,
/// and gain 6 Vigor; if wrong, gain 6 Stretch.
/// </summary>
internal sealed class KierkegaardBridgeVoucherState
{
    public const decimal CorrectVigor = 6m;
    public const decimal WrongStretch = 6m;

    public bool WagerCheckedThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn() => WagerCheckedThisTurn = false;

    public bool TryClaimWager()
    {
        if (WagerCheckedThisTurn) return false;
        WagerCheckedThisTurn = true;
        return true;
    }

    internal KierkegaardBridgeVoucherState Copy() => (KierkegaardBridgeVoucherState)MemberwiseClone();
}
