namespace STS2Philosophers;

internal sealed class AustinWitnessSealState
{
    internal AustinWitnessSealState CopyForRelic() => (AustinWitnessSealState)MemberwiseClone();

    public const int MaxPowerReplaysPerCombat = 2;
    public const int MaxBufferGrantsPerCombat = 3;
    public const int KeywordDrawCount = 2;

    private int _powersReplayedThisCombat;
    private int _buffersGrantedThisCombat;
    private bool _keywordTriggeredThisTurn;

    public int PowersReplayedThisCombat => _powersReplayedThisCombat;
    public int BuffersGrantedThisCombat => _buffersGrantedThisCombat;

    public void BeginCombat()
    {
        _powersReplayedThisCombat = 0;
        _buffersGrantedThisCombat = 0;
        _keywordTriggeredThisTurn = false;
    }

    public void BeginTurn()
    {
        _keywordTriggeredThisTurn = false;
    }

    public bool CanReplayNextPower() => _powersReplayedThisCombat < MaxPowerReplaysPerCombat;

    public bool ObservePowerPlayed()
    {
        if (_powersReplayedThisCombat >= MaxPowerReplaysPerCombat)
            return false;
        _powersReplayedThisCombat++;
        return true;
    }

    public (bool Triggered, bool GrantsBuffer) TryClaimKeywordTurnTrigger(bool hasKeyword)
    {
        if (!hasKeyword || _keywordTriggeredThisTurn)
            return (false, false);

        _keywordTriggeredThisTurn = true;
        bool grantsBuffer = _buffersGrantedThisCombat < MaxBufferGrantsPerCombat;
        if (grantsBuffer)
            _buffersGrantedThisCombat++;
        return (true, grantsBuffer);
    }
}
