namespace STS2Philosophers;

internal sealed class DeleuzeRhizomeMapState
{
    public bool FirstPlayClaimed { get; private set; }

    public void BeginCombat()
    {
        FirstPlayClaimed = false;
    }

    public void BeginTurn()
    {
        FirstPlayClaimed = false;
    }

    public bool TryClaimFirstPlay()
    {
        if (FirstPlayClaimed) return false;
        FirstPlayClaimed = true;
        return true;
    }

    internal DeleuzeRhizomeMapState Copy() => (DeleuzeRhizomeMapState)MemberwiseClone();
}
