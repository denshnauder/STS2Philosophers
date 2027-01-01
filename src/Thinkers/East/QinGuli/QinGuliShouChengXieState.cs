namespace STS2Philosophers;

internal record struct QinGuliShouChengXieState
{
    public const int BlockPerAttacker = 8;
    public const int EnergyReward = 1;
    public const int DrawReward = 1;
    public const int WeakStacks = 1;
    public const int VulnerableStacks = 1;

    public bool HasActiveDefenseWindow { get; internal set; }

    public bool EnemyDamageTaken { get; internal set; }

    public int LastBoundaryTurn { get; internal set; }

    public int LastIntentSampleTurn { get; internal set; }

    public int LastRewardedTurn { get; internal set; }

    public bool BeginPlayerTurn(int turnNumber, out bool shouldGrantReward)
    {
        shouldGrantReward = false;
        if (turnNumber <= 0 || turnNumber <= LastBoundaryTurn)
        {
            return false;
        }

        shouldGrantReward = HasActiveDefenseWindow && !EnemyDamageTaken;
        if (shouldGrantReward)
        {
            LastRewardedTurn = turnNumber;
        }

        LastBoundaryTurn = turnNumber;
        HasActiveDefenseWindow = false;
        EnemyDamageTaken = false;
        return true;
    }

    public bool SampleEnemyIntents(
        int turnNumber,
        int attackingEnemyCount,
        out int blockAmount)
    {
        blockAmount = 0;
        if (turnNumber <= 0
            || turnNumber != LastBoundaryTurn
            || LastIntentSampleTurn == turnNumber)
        {
            return false;
        }

        LastIntentSampleTurn = turnNumber;
        HasActiveDefenseWindow = attackingEnemyCount > 0;
        EnemyDamageTaken = false;
        blockAmount = Math.Max(0, attackingEnemyCount) * BlockPerAttacker;
        return true;
    }

    public bool RecordEnemyHpLoss(int unblockedDamage)
    {
        if (!HasActiveDefenseWindow
            || EnemyDamageTaken
            || unblockedDamage <= 0)
        {
            return false;
        }

        EnemyDamageTaken = true;
        return true;
    }

    public void Reset()
    {
        this = default;
    }
}
