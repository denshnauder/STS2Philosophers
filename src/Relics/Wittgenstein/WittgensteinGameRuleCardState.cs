namespace STS2Philosophers;

internal enum WittgensteinRuleKind
{
    None,
    SameCost,
    SameType,
}

internal sealed class WittgensteinGameRuleCardState
{
    internal WittgensteinGameRuleCardState CopyForRelic() => (WittgensteinGameRuleCardState)MemberwiseClone();

    public const int ThornsReward = 4;

    private WittgensteinRuleKind _activeRule = WittgensteinRuleKind.None;
    private bool _triggeredThisTurn;
    private bool _hasPrev;
    private int _prevCost;
    private bool _prevCostsX;
    private int _prevType;

    public WittgensteinRuleKind ActiveRule => _activeRule;
    public bool TriggeredThisTurn => _triggeredThisTurn;

    public void BeginCombat()
    {
        _activeRule = WittgensteinRuleKind.None;
        _triggeredThisTurn = false;
        _hasPrev = false;
    }

    public void BeginTurn()
    {
        _triggeredThisTurn = false;
        _hasPrev = false;
    }

    public bool TryChooseRule(WittgensteinRuleKind rule)
    {
        if (_activeRule != WittgensteinRuleKind.None || rule == WittgensteinRuleKind.None)
            return false;
        _activeRule = rule;
        return true;
    }

    public bool WouldTrigger(int cardType, bool costsX, int energyCost)
    {
        if (_activeRule == WittgensteinRuleKind.None || _triggeredThisTurn || !_hasPrev)
            return false;

        return _activeRule switch
        {
            WittgensteinRuleKind.SameCost => !_prevCostsX && !costsX && _prevCost == energyCost,
            WittgensteinRuleKind.SameType => _prevType == cardType,
            _ => false,
        };
    }

    public bool ObserveCardPlayed(int cardType, bool costsX, int energyCost)
    {
        if (_activeRule == WittgensteinRuleKind.None)
            return false;

        bool matched = false;
        if (!_triggeredThisTurn && _hasPrev)
        {
            matched = _activeRule switch
            {
                WittgensteinRuleKind.SameCost => !_prevCostsX && !costsX && _prevCost == energyCost,
                WittgensteinRuleKind.SameType => _prevType == cardType,
                _ => false,
            };
        }

        _hasPrev = true;
        _prevType = cardType;
        _prevCostsX = costsX;
        _prevCost = energyCost;

        if (!matched)
            return false;

        _triggeredThisTurn = true;
        return true;
    }
}
