namespace STS2Philosophers;

internal sealed class AnaxagorasMixtureVialState
{
    public const int InspectCount = 5;

    public bool PreDrawClaimed { get; private set; }

    public void BeginCombat()
    {
        PreDrawClaimed = false;
    }

    public void BeginTurn()
    {
        PreDrawClaimed = false;
    }

    public bool TryClaimPreDraw()
    {
        if (PreDrawClaimed) return false;
        PreDrawClaimed = true;
        return true;
    }

    internal AnaxagorasMixtureVialState Copy() => (AnaxagorasMixtureVialState)MemberwiseClone();
}
