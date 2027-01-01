namespace STS2Philosophers;

internal sealed class FregeTwinStarTagState
{
    internal FregeTwinStarTagState CopyForRelic()
    {
        var copy = (FregeTwinStarTagState)MemberwiseClone();
        copy._firstAttackByTarget = new(_firstAttackByTarget, _firstAttackByTarget.Comparer);
        return copy;
    }

    public const decimal SecondAttackMultiplier = 1.5m;
    private Dictionary<object, string> _firstAttackByTarget = new(ReferenceEqualityComparer.Instance);
    private bool _triggeredThisTurn;

    public bool TriggeredThisTurn => _triggeredThisTurn;

    public void BeginCombat()
    {
        _firstAttackByTarget.Clear();
        _triggeredThisTurn = false;
    }

    public void BeginTurn()
    {
        _firstAttackByTarget.Clear();
        _triggeredThisTurn = false;
    }

    public bool WouldTriggerSecondDifferentAttack(object target, string cardId) =>
        !_triggeredThisTurn
        && !string.IsNullOrEmpty(cardId)
        && _firstAttackByTarget.TryGetValue(target, out string? firstId)
        && !string.Equals(firstId, cardId, StringComparison.Ordinal);

    public bool ObserveAttackPlayed(object target, string cardId)
    {
        if (string.IsNullOrEmpty(cardId))
            return false;

        if (!_firstAttackByTarget.TryGetValue(target, out string? firstId))
        {
            _firstAttackByTarget[target] = cardId;
            return false;
        }

        if (_triggeredThisTurn || string.Equals(firstId, cardId, StringComparison.Ordinal))
            return false;

        _triggeredThisTurn = true;
        return true;
    }
}
