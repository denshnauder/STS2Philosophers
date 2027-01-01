namespace STS2Philosophers;

internal enum HanFeiZhuBiBuCardKind
{
    Attack,
    Skill,
    Other,
}

internal enum HanFeiZhuBiBuPenaltyKind
{
    None,
    LoseBlock,
    LoseHp,
}

internal readonly record struct HanFeiZhuBiBuPenalty(
    HanFeiZhuBiBuPenaltyKind Kind,
    int Amount);

internal struct HanFeiZhuBiBuState
{
    public const int ThirdCardPlayIndex = 3;
    public const int PenaltyStartPlayIndex = 4;
    public const int BlockLossAmount = 4;
    public const int HpLossAmount = 1;

    private HashSet<object>? _countedPlayTokens;
    private HashSet<object>? _penalizedPlayTokens;

    internal void CloneCollections()
    {
        if (_countedPlayTokens is not null)
            _countedPlayTokens = new HashSet<object>(_countedPlayTokens, _countedPlayTokens.Comparer);
        if (_penalizedPlayTokens is not null)
            _penalizedPlayTokens = new HashSet<object>(_penalizedPlayTokens, _penalizedPlayTokens.Comparer);
    }

    public int ManualCardsPlayedThisTurn { get; private set; }

    public bool HasGrantedEnergyThisTurn { get; private set; }

    public bool HasTriggeredThirdCardReplayThisTurn { get; private set; }

    public void BeginCombat()
    {
        ResetTurn();
    }

    public void BeginTurn()
    {
        ResetTurn();
    }

    public bool TryClaimTurnStartEnergy()
    {
        if (HasGrantedEnergyThisTurn)
        {
            return false;
        }

        HasGrantedEnergyThisTurn = true;
        return true;
    }

    public bool ShouldAddExtraPlayForNextManualCard(HanFeiZhuBiBuCardKind cardKind, bool isManualPlay)
    {
        if (!isManualPlay
            || HasTriggeredThirdCardReplayThisTurn
            || ManualCardsPlayedThisTurn != ThirdCardPlayIndex - 1)
        {
            return false;
        }

        return cardKind is HanFeiZhuBiBuCardKind.Attack or HanFeiZhuBiBuCardKind.Skill;
    }

    public bool TryMarkThirdCardReplayTriggered()
    {
        if (HasTriggeredThirdCardReplayThisTurn)
        {
            return false;
        }

        HasTriggeredThirdCardReplayThisTurn = true;
        return true;
    }

    public int RecordManualCardPlay(bool isAutoPlay, bool isFirstInSeries, object playToken)
    {
        ArgumentNullException.ThrowIfNull(playToken);

        if (isAutoPlay || !isFirstInSeries)
        {
            return 0;
        }

        _countedPlayTokens ??= new HashSet<object>(ReferenceEqualityComparer.Instance);
        if (!_countedPlayTokens.Add(playToken))
        {
            return ManualCardsPlayedThisTurn;
        }

        ManualCardsPlayedThisTurn++;
        return ManualCardsPlayedThisTurn;
    }

    public HanFeiZhuBiBuPenalty EvaluatePenaltyAfterCardPlayed(
        bool isAutoPlay,
        bool isFirstInSeries,
        object playToken,
        int currentBlock)
    {
        ArgumentNullException.ThrowIfNull(playToken);

        if (isAutoPlay || !isFirstInSeries)
        {
            return new HanFeiZhuBiBuPenalty(HanFeiZhuBiBuPenaltyKind.None, 0);
        }

        // Ensure direct AfterCardPlayed paths still advance the counter once.
        int playNumber = RecordManualCardPlay(isAutoPlay, isFirstInSeries, playToken);
        if (playNumber < PenaltyStartPlayIndex)
        {
            return new HanFeiZhuBiBuPenalty(HanFeiZhuBiBuPenaltyKind.None, 0);
        }

        _penalizedPlayTokens ??= new HashSet<object>(ReferenceEqualityComparer.Instance);
        if (!_penalizedPlayTokens.Add(playToken))
        {
            return new HanFeiZhuBiBuPenalty(HanFeiZhuBiBuPenaltyKind.None, 0);
        }

        if (currentBlock > 0)
        {
            return new HanFeiZhuBiBuPenalty(
                HanFeiZhuBiBuPenaltyKind.LoseBlock,
                Math.Min(BlockLossAmount, currentBlock));
        }

        return new HanFeiZhuBiBuPenalty(HanFeiZhuBiBuPenaltyKind.LoseHp, HpLossAmount);
    }

    public void RestoreTurnState(
        int manualCardsPlayedThisTurn,
        bool hasGrantedEnergyThisTurn,
        bool hasTriggeredThirdCardReplayThisTurn)
    {
        ManualCardsPlayedThisTurn = Math.Max(0, manualCardsPlayedThisTurn);
        HasGrantedEnergyThisTurn = hasGrantedEnergyThisTurn;
        HasTriggeredThirdCardReplayThisTurn = hasTriggeredThirdCardReplayThisTurn;
        _countedPlayTokens = null;
        _penalizedPlayTokens = null;
    }

    public void EndTurn()
    {
        ResetTurn();
    }

    public void EndCombat()
    {
        ResetTurn();
    }

    private void ResetTurn()
    {
        ManualCardsPlayedThisTurn = 0;
        HasGrantedEnergyThisTurn = false;
        HasTriggeredThirdCardReplayThisTurn = false;
        _countedPlayTokens = null;
        _penalizedPlayTokens = null;
    }
}
