namespace STS2Philosophers;

internal enum KongziMuduoOrder
{
    Undecided,
    Honored,
    Dishonored,
}

internal enum KongziMuduoCardKind
{
    Attack,
    Skill,
    OtherNonAttack,
}

internal struct KongziMuduoState
{
    public const int DefaultStrengthCap = 4;

    private bool _streakBroken;
    private bool _pendingSkillReward;
    private HashSet<object>? _beforeTokens;
    private HashSet<object>? _afterTokens;

    internal void CloneCollections()
    {
        if (_beforeTokens is not null)
            _beforeTokens = new HashSet<object>(_beforeTokens, _beforeTokens.Comparer);
        if (_afterTokens is not null)
            _afterTokens = new HashSet<object>(_afterTokens, _afterTokens.Comparer);
    }

    public KongziMuduoOrder Order { get; private set; }

    public int GrantedStrength { get; private set; }

    public bool IsStreakBroken => _streakBroken;

    public void BeginTurn()
    {
        Order = KongziMuduoOrder.Undecided;
        GrantedStrength = 0;
        _streakBroken = false;
        _pendingSkillReward = false;
        _beforeTokens = null;
        _afterTokens = null;
    }

    /// <summary>
    /// Evaluates a played card at BeforeCardPlayed.
    /// Returns true if this card triggers the first-card-Attack discourtesy penalty.
    /// </summary>
    public bool ObserveCardBeforePlay(KongziMuduoCardKind cardKind, object? playToken = null)
    {
        if (playToken is not null)
        {
            _beforeTokens ??= new HashSet<object>(ReferenceEqualityComparer.Instance);
            if (!_beforeTokens.Add(playToken))
            {
                return false;
            }
        }

        _pendingSkillReward = false;

        if (Order == KongziMuduoOrder.Undecided)
        {
            if (cardKind == KongziMuduoCardKind.Attack)
            {
                Order = KongziMuduoOrder.Dishonored;
                _streakBroken = true;
                return true;
            }

            Order = KongziMuduoOrder.Honored;
            if (cardKind == KongziMuduoCardKind.Skill)
            {
                _pendingSkillReward = true;
            }

            return false;
        }

        if (Order != KongziMuduoOrder.Honored || _streakBroken)
        {
            return false;
        }

        if (cardKind == KongziMuduoCardKind.Skill)
        {
            _pendingSkillReward = true;
        }
        else
        {
            _streakBroken = true;
        }

        return false;
    }

    public int GetNextSkillStrengthToGrant(int strengthCap = DefaultStrengthCap, object? playToken = null)
    {
        if (playToken is not null)
        {
            _afterTokens ??= new HashSet<object>(ReferenceEqualityComparer.Instance);
            if (!_afterTokens.Add(playToken))
            {
                return 0;
            }
        }

        if (Order != KongziMuduoOrder.Honored
            || _streakBroken
            || !_pendingSkillReward
            || GrantedStrength >= strengthCap)
        {
            _pendingSkillReward = false;
            return 0;
        }

        _pendingSkillReward = false;
        return Math.Min(1, strengthCap - GrantedStrength);
    }

    public void RecordGrantedStrength(int amount, int strengthCap = DefaultStrengthCap)
    {
        if (amount > 0)
        {
            GrantedStrength = Math.Min(strengthCap, GrantedStrength + amount);
        }
    }

    public void EndTurn()
    {
        Order = KongziMuduoOrder.Undecided;
        GrantedStrength = 0;
        _streakBroken = false;
        _pendingSkillReward = false;
        _beforeTokens = null;
        _afterTokens = null;
    }
}
