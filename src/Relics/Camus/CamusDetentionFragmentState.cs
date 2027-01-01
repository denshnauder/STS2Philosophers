namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【扣押令残页】 (CamusDetentionFragment):
/// First time each turn you play a single-target Attack against the highest-HP living enemy,
/// that card deals 50% more damage and grants you 6 Thorns.
/// While your HP is below 50%, gain 1 Energy and 4 Plating at the start of each turn.
/// </summary>
internal sealed class CamusDetentionFragmentState
{
    public const decimal DamageMultiplier = 1.5m;
    public const decimal AttackThorns = 6m;
    public const decimal LowHpTurnEnergy = 1m;
    public const decimal LowHpTurnPlating = 4m;

    public bool FirstHighestHpAttackClaimedThisTurn { get; private set; }
    public bool TurnStartClaimedThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        FirstHighestHpAttackClaimedThisTurn = false;
        TurnStartClaimedThisTurn = false;
    }

    public bool TryClaimFirstHighestHpAttack()
    {
        if (FirstHighestHpAttackClaimedThisTurn) return false;
        FirstHighestHpAttackClaimedThisTurn = true;
        return true;
    }

    public bool TryClaimTurnStart()
    {
        if (TurnStartClaimedThisTurn) return false;
        TurnStartClaimedThisTurn = true;
        return true;
    }

    public static bool IsBelowHalfHp(int currentHp, int maxHp) =>
        maxHp > 0 && currentHp * 2 < maxHp;

    internal CamusDetentionFragmentState Copy() => (CamusDetentionFragmentState)MemberwiseClone();
}
