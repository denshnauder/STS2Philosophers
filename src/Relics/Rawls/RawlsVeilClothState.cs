namespace STS2Philosophers;

internal enum RawlsVeilResolution
{
    None,
    MissAddToHandAndBlock,
    HitFreeFirstPlay,
    HitXCostNoDiscount,
}

/// <summary>
/// Pure turn-scoped combat logic for 【遮名布】 (RawlsVeilCloth).
/// </summary>
internal sealed class RawlsVeilClothState
{
    internal RawlsVeilClothState CopyForRelic() => (RawlsVeilClothState)MemberwiseClone();

    public const decimal GuaranteeMissBlock = 8m;

    public bool HasDesignatedThisTurn { get; private set; }
    public bool ResolvedThisTurn { get; private set; }
    public bool FreePlayPendingThisTurn { get; private set; }
    public bool FreePlayConsumedThisTurn { get; private set; }

    public void BeginCombat() => ResetTurn();

    public void BeginTurn() => ResetTurn();

    public void EndTurn() => ResetTurn();

    public bool TryRecordDesignation()
    {
        if (HasDesignatedThisTurn || ResolvedThisTurn) return false;
        HasDesignatedThisTurn = true;
        return true;
    }

    public RawlsVeilResolution ResolvePostDraw(bool wasDrawnNormally, bool costsX)
    {
        if (!HasDesignatedThisTurn || ResolvedThisTurn)
            return RawlsVeilResolution.None;

        ResolvedThisTurn = true;
        if (!wasDrawnNormally)
            return RawlsVeilResolution.MissAddToHandAndBlock;

        if (costsX)
            return RawlsVeilResolution.HitXCostNoDiscount;

        FreePlayPendingThisTurn = true;
        return RawlsVeilResolution.HitFreeFirstPlay;
    }

    public bool TryConsumeFreePlay()
    {
        if (!FreePlayPendingThisTurn || FreePlayConsumedThisTurn)
            return false;

        FreePlayPendingThisTurn = false;
        FreePlayConsumedThisTurn = true;
        return true;
    }

    private void ResetTurn()
    {
        HasDesignatedThisTurn = false;
        ResolvedThisTurn = false;
        FreePlayPendingThisTurn = false;
        FreePlayConsumedThisTurn = false;
    }
}
