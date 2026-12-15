namespace STS2Philosophers;

internal record struct MoziMoSeZhuJianState
{
    public const int BlockAmount = 6;
    public const int StrengthReward = 1;
    public const int DexterityReward = 1;
    public const int HealReward = 2;

    public bool CurrentTurnUnharmed { get; internal set; }

    public int LastBoundaryTurn { get; internal set; }

    public int LastRewardedTurn { get; internal set; }

    public int LastBlockGrantedTurn { get; internal set; }

    public bool BeginPlayerTurn(int turnNumber)
    {
        if (turnNumber <= 0 || turnNumber <= LastBoundaryTurn)
        {
            return false;
        }

        LastBoundaryTurn = turnNumber;
        CurrentTurnUnharmed = true;
        return true;
    }

    public bool RecordHpChange(decimal delta)
    {
        if (delta >= 0m || LastBoundaryTurn <= 0 || !CurrentTurnUnharmed)
        {
            return false;
        }

        CurrentTurnUnharmed = false;
        return true;
    }

    public bool TryClaimTurnEndReward(int turnNumber)
    {
        if (turnNumber <= 0
            || turnNumber != LastBoundaryTurn
            || LastRewardedTurn == turnNumber
            || !CurrentTurnUnharmed)
        {
            return false;
        }

        LastRewardedTurn = turnNumber;
        return true;
    }

    public bool TryMarkBlockGranted(int turnNumber)
    {
        if (turnNumber <= 0 || LastBlockGrantedTurn == turnNumber)
        {
            return false;
        }

        LastBlockGrantedTurn = turnNumber;
        return true;
    }

    public void Reset()
    {
        this = default;
    }
}
