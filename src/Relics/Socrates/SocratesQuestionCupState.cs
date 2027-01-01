namespace STS2Philosophers;

internal enum SocratesCupVariant
{
    None,
    Verify,
    Revise,
}

internal sealed class SocratesQuestionCupState
{
    internal SocratesQuestionCupState CopyForRelic() => (SocratesQuestionCupState)MemberwiseClone();

    public const int VerifyCostReduction = 1;
    public const int ReviseStretchReward = 4;

    public bool Turn1RedrawClaimed { get; private set; }
    public bool TurnEndClaimed { get; private set; }

    public static string EncodeVariant(SocratesCupVariant variant) => variant switch
    {
        SocratesCupVariant.Verify => "VERIFY",
        SocratesCupVariant.Revise => "REVISE",
        _ => string.Empty,
    };

    public static SocratesCupVariant ParseVariant(string? payload) => payload switch
    {
        "VERIFY" => SocratesCupVariant.Verify,
        "REVISE" => SocratesCupVariant.Revise,
        _ => SocratesCupVariant.None,
    };

    public void BeginCombat()
    {
        Turn1RedrawClaimed = false;
        TurnEndClaimed = false;
    }

    public void BeginTurn()
    {
        TurnEndClaimed = false;
    }

    public bool TryClaimTurn1Redraw()
    {
        if (Turn1RedrawClaimed) return false;
        Turn1RedrawClaimed = true;
        return true;
    }

    public bool TryClaimTurnEnd()
    {
        if (TurnEndClaimed) return false;
        TurnEndClaimed = true;
        return true;
    }
}
