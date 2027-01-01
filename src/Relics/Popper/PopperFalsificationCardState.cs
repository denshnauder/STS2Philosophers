namespace STS2Philosophers;

internal sealed class PopperFalsificationCardState
{
    public bool FirstAttackClaimed { get; private set; }

    public void BeginCombat()
    {
        FirstAttackClaimed = false;
    }

    public void BeginTurn()
    {
        FirstAttackClaimed = false;
    }

    public bool TryClaimFirstAttack()
    {
        if (FirstAttackClaimed) return false;
        FirstAttackClaimed = true;
        return true;
    }

    internal PopperFalsificationCardState Copy() => (PopperFalsificationCardState)MemberwiseClone();
}
