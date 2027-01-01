namespace STS2Philosophers;

internal struct ZhuangziDaHuState
{
    private HashSet<object>? _processedCallbackTokens;

    internal void CloneCollections()
    {
        if (_processedCallbackTokens is not null)
            _processedCallbackTokens = new HashSet<object>(_processedCallbackTokens, _processedCallbackTokens.Comparer);
    }

    public int CardsPlayedThisTurn { get; private set; }

    public int LastStartedTurn { get; private set; }

    public int LastEvaluatedTurn { get; private set; }

    public int PendingRewardTurn { get; private set; }

    public int PendingTurnStartRewardTurn { get; private set; }

    public int DiscountedPlaysRemaining { get; private set; }

    public void BeginCombat()
    {
        CardsPlayedThisTurn = 0;
        LastStartedTurn = 0;
        LastEvaluatedTurn = 0;
        PendingRewardTurn = 0;
        PendingTurnStartRewardTurn = 0;
        DiscountedPlaysRemaining = 0;
        _processedCallbackTokens = null;
    }

    public bool BeginPlayerTurn(int turnNumber)
    {
        if (turnNumber <= 0 || turnNumber <= LastStartedTurn)
        {
            return false;
        }

        LastStartedTurn = turnNumber;
        CardsPlayedThisTurn = 0;
        bool hasPendingReward = PendingRewardTurn == turnNumber;
        PendingTurnStartRewardTurn = hasPendingReward ? turnNumber : 0;
        DiscountedPlaysRemaining = hasPendingReward ? 1 : 0;
        if (PendingRewardTurn <= turnNumber)
        {
            PendingRewardTurn = 0;
        }

        _processedCallbackTokens = null;
        return true;
    }

    public bool TryTakePendingTurnStartReward(int turnNumber)
    {
        if (turnNumber <= 0 || PendingTurnStartRewardTurn != turnNumber)
        {
            return false;
        }

        PendingTurnStartRewardTurn = 0;
        return true;
    }

    public bool CanDiscountFirstCard => DiscountedPlaysRemaining > 0;

    public bool CanTriggerFirstCardReplay => DiscountedPlaysRemaining > 0;

    public bool TryConsumeFirstCardReplay()
    {
        if (DiscountedPlaysRemaining <= 0)
        {
            return false;
        }

        DiscountedPlaysRemaining = 0;
        return true;
    }

    public void ConsumeFirstCardBonusOnPlay()
    {
        DiscountedPlaysRemaining = 0;
    }

    public bool RecordCardPlayed(object callbackToken, bool isFirstInSeries = true)
    {
        ArgumentNullException.ThrowIfNull(callbackToken);

        _processedCallbackTokens ??= new HashSet<object>(ReferenceEqualityComparer.Instance);
        if (!_processedCallbackTokens.Add(callbackToken))
        {
            return false;
        }

        if (!isFirstInSeries)
        {
            return false;
        }

        CardsPlayedThisTurn++;
        DiscountedPlaysRemaining = 0;
        return true;
    }

    public bool TryQualifyTurn(int turnNumber, int maximumCardsPlayed)
    {
        if (turnNumber < 1 || turnNumber <= LastEvaluatedTurn)
        {
            return false;
        }

        LastEvaluatedTurn = turnNumber;
        PendingTurnStartRewardTurn = 0;
        DiscountedPlaysRemaining = 0;
        if (CardsPlayedThisTurn > maximumCardsPlayed)
        {
            PendingRewardTurn = 0;
            return false;
        }

        PendingRewardTurn = turnNumber + 1;
        return true;
    }

    public void RestoreCardsPlayedThisTurn(int cardsPlayed)
    {
        CardsPlayedThisTurn = Math.Max(0, cardsPlayed);
        _processedCallbackTokens = null;
    }

    public void RestoreLastStartedTurn(int turnNumber)
    {
        LastStartedTurn = Math.Max(0, turnNumber);
    }

    public void RestoreLastEvaluatedTurn(int turnNumber)
    {
        LastEvaluatedTurn = Math.Max(0, turnNumber);
    }

    public void RestorePendingRewardTurn(int turnNumber)
    {
        PendingRewardTurn = Math.Max(0, turnNumber);
    }

    public void RestorePendingTurnStartRewardTurn(int turnNumber)
    {
        PendingTurnStartRewardTurn = Math.Max(0, turnNumber);
    }

    public void RestoreDiscountedPlaysRemaining(int count)
    {
        DiscountedPlaysRemaining = Math.Clamp(count, 0, 1);
        _processedCallbackTokens = null;
    }

    public void EndCombat()
    {
        BeginCombat();
    }
}
