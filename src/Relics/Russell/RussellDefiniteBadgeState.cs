namespace STS2Philosophers;

internal enum RussellDefiniteBadgeVariant
{
    DefiniteDescription,
    LogicalAtomism,
}

internal sealed class RussellDefiniteBadgeState
{
    internal RussellDefiniteBadgeState CopyForRelic() => (RussellDefiniteBadgeState)MemberwiseClone();

    public const int DefiniteStretchAmount = 8;
    public const int AtomismPullMax = 2;
    public const int AtomismBonusAmount = 6;

    private bool _definiteTriggeredThisTurn;
    private bool _atomismCombatStartTriggered;

    public static string EncodeVariant(RussellDefiniteBadgeVariant variant) => variant switch
    {
        RussellDefiniteBadgeVariant.LogicalAtomism => "LOGICAL_ATOMISM",
        _ => "DEFINITE_DESCRIPTION",
    };

    public static RussellDefiniteBadgeVariant ParseVariant(string? payload) => payload switch
    {
        "LOGICAL_ATOMISM" => RussellDefiniteBadgeVariant.LogicalAtomism,
        _ => RussellDefiniteBadgeVariant.DefiniteDescription,
    };

    public void BeginCombat()
    {
        _definiteTriggeredThisTurn = false;
        _atomismCombatStartTriggered = false;
    }

    public void BeginTurn()
    {
        _definiteTriggeredThisTurn = false;
    }

    public bool TryClaimDefiniteFirstPlay()
    {
        if (_definiteTriggeredThisTurn) return false;
        _definiteTriggeredThisTurn = true;
        return true;
    }

    public bool TryClaimAtomismCombatStart()
    {
        if (_atomismCombatStartTriggered) return false;
        _atomismCombatStartTriggered = true;
        return true;
    }
}
