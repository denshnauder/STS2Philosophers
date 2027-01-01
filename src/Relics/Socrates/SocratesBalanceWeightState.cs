namespace STS2Philosophers;

internal enum SocratesWeightVariant
{
    None,
    Motive,
    Commit,
    Weigh,
}

internal sealed class SocratesBalanceWeightState
{
    internal SocratesBalanceWeightState CopyForRelic() => (SocratesBalanceWeightState)MemberwiseClone();

    public const int CostReduction = 1;
    public const int MotiveVigorReward = 4;
    public const int CommitPlatingPerRetained = 3;
    public const int WeighExhaustsPerHeal = 2;
    public const int WeighHealAmount = 2;

    public bool TurnStartClaimed { get; private set; }
    public bool TurnEndClaimed { get; private set; }
    public int ExhaustsInCombat { get; private set; }

    public static string EncodeVariant(SocratesWeightVariant variant) => variant switch
    {
        SocratesWeightVariant.Motive => "MOTIVE",
        SocratesWeightVariant.Commit => "COMMIT",
        SocratesWeightVariant.Weigh => "WEIGH",
        _ => string.Empty,
    };

    public static SocratesWeightVariant ParseVariant(string? payload) => payload switch
    {
        "MOTIVE" => SocratesWeightVariant.Motive,
        "COMMIT" => SocratesWeightVariant.Commit,
        "WEIGH" => SocratesWeightVariant.Weigh,
        _ => SocratesWeightVariant.None,
    };

    public void BeginCombat()
    {
        TurnStartClaimed = false;
        TurnEndClaimed = false;
        ExhaustsInCombat = 0;
    }

    public void BeginTurn()
    {
        TurnStartClaimed = false;
        TurnEndClaimed = false;
    }

    public bool TryClaimTurnStart()
    {
        if (TurnStartClaimed) return false;
        TurnStartClaimed = true;
        return true;
    }

    public bool TryClaimTurnEnd()
    {
        if (TurnEndClaimed) return false;
        TurnEndClaimed = true;
        return true;
    }

    public bool ObserveExhaust()
    {
        ExhaustsInCombat++;
        return ExhaustsInCombat % WeighExhaustsPerHeal == 0;
    }
}
