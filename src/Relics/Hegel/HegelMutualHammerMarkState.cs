namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【双人锤记】 (HegelMutualHammerMark):
/// The first time each turn you play 2 consecutive differently-named Attacks,
/// play the 2nd Attack an extra time and apply 2 Vulnerable to its target.
/// </summary>
internal sealed class HegelMutualHammerMarkState
{
    internal HegelMutualHammerMarkState CopyForRelic() => (HegelMutualHammerMarkState)MemberwiseClone();

    public const decimal VulnerableAmount = 2m;

    public bool TriggeredThisTurn { get; private set; }
    public string? LastAttackCardId { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        TriggeredThisTurn = false;
        LastAttackCardId = null;
    }

    public bool WouldTriggerOnNextAttack(string cardId) =>
        !TriggeredThisTurn
        && !string.IsNullOrEmpty(LastAttackCardId)
        && !string.IsNullOrEmpty(cardId)
        && !string.Equals(LastAttackCardId, cardId, StringComparison.Ordinal);

    public bool ObserveAttack(string cardId)
    {
        bool matched = !TriggeredThisTurn
            && !string.IsNullOrEmpty(LastAttackCardId)
            && !string.Equals(LastAttackCardId, cardId, StringComparison.Ordinal);
        LastAttackCardId = cardId;
        if (matched)
        {
            TriggeredThisTurn = true;
            return true;
        }
        return false;
    }

    public void ObserveNonAttack()
    {
        LastAttackCardId = null;
    }
}
