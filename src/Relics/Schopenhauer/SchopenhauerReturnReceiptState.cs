namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【退货凭单】 (SchopenhauerReturnReceipt):
/// At the end of each turn, if you played no Attack this turn, gain 2 Regen and 6 Plating.
/// Whenever you take damage from an enemy, apply 1 Weak to the attacker and deal 6 thorns damage.
/// </summary>
internal sealed class SchopenhauerReturnReceiptState
{
    public const decimal EndOfTurnRegen = 2m;
    public const decimal EndOfTurnPlating = 6m;
    public const decimal CounterWeak = 1m;
    public const decimal CounterThornsDamage = 6m;

    public bool AttackPlayedThisTurn { get; private set; }
    public bool EndOfTurnClaimedThisTurn { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        AttackPlayedThisTurn = false;
        EndOfTurnClaimedThisTurn = false;
    }

    public void RecordAttackPlayed() => AttackPlayedThisTurn = true;

    public bool TryClaimEndOfTurnReward()
    {
        if (EndOfTurnClaimedThisTurn || AttackPlayedThisTurn) return false;
        EndOfTurnClaimedThisTurn = true;
        return true;
    }

    internal SchopenhauerReturnReceiptState Copy() => (SchopenhauerReturnReceiptState)MemberwiseClone();
}
