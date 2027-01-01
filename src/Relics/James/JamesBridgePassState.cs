namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【桥头路票】 (JamesBridgePass):
/// Combat start: gain 1 Buffer.
/// Whenever you lose HP or trigger Buffer, immediately draw 2 cards and gain 8 Vigor.
/// </summary>
internal sealed class JamesBridgePassState
{
    public const decimal CombatStartBuffer = 1m;
    public const decimal TriggerDraw = 2m;
    public const decimal TriggerVigor = 8m;

    public bool CombatStartClaimed { get; private set; }

    public void BeginCombat()
    {
        CombatStartClaimed = false;
    }

    public bool TryClaimCombatStart()
    {
        if (CombatStartClaimed) return false;
        CombatStartClaimed = true;
        return true;
    }

    internal JamesBridgePassState Copy() => (JamesBridgePassState)MemberwiseClone();
}
