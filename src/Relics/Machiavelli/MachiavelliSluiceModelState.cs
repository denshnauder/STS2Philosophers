namespace STS2Philosophers;

/// <summary>
/// Combat state for 【水闸模型】 (MachiavelliSluiceModel):
/// At the end of each turn, if any enemy has a non-attack intent, gain 6 Plating and you may Retain up to 2 cards;
/// whenever any enemy intends to attack (at turn start), gain 8 Thorns and gain 1 Energy per retained card in hand (up to 2).
/// </summary>
internal sealed class MachiavelliSluiceModelState
{
    public const decimal PlatingAmount = 6m;
    public const int MaxRetainCards = 2;
    public const decimal ThornsAmount = 8m;
    public const int MaxBonusEnergy = 2;

    public bool TurnEndClaimed { get; private set; }
    public bool TurnStartClaimed { get; private set; }
    public int RetainedCardsForNextTurn { get; private set; }

    public void BeginCombat()
    {
        TurnEndClaimed = false;
        TurnStartClaimed = false;
        RetainedCardsForNextTurn = 0;
    }

    public void BeginTurn()
    {
        TurnEndClaimed = false;
        TurnStartClaimed = false;
    }

    public void EndCombat()
    {
        TurnEndClaimed = false;
        TurnStartClaimed = false;
        RetainedCardsForNextTurn = 0;
    }

    public bool TryClaimTurnEnd()
    {
        if (TurnEndClaimed) return false;
        TurnEndClaimed = true;
        return true;
    }

    public void RecordRetainedCards(int count) =>
        RetainedCardsForNextTurn = Math.Clamp(count, 0, MaxBonusEnergy);

    public (bool Triggered, int BonusEnergy) EvaluateTurnStart(bool anyEnemyAttacking)
    {
        if (TurnStartClaimed) return (false, 0);
        TurnStartClaimed = true;
        int retained = RetainedCardsForNextTurn;
        RetainedCardsForNextTurn = 0;
        if (!anyEnemyAttacking) return (false, 0);
        return (true, Math.Clamp(retained, 0, MaxBonusEnergy));
    }

    internal MachiavelliSluiceModelState Copy() => (MachiavelliSluiceModelState)MemberwiseClone();
}
