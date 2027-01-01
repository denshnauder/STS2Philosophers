namespace STS2Philosophers;

internal sealed class HobbesNightWatchMasterKeyState
{
    internal HobbesNightWatchMasterKeyState CopyForRelic() => (HobbesNightWatchMasterKeyState)MemberwiseClone();

    public const int DamagePerOtherCardInHand = 6;
    public const int EndTurnBlockReward = 15;

    public bool FirstAttackPlayedThisTurn { get; private set; }
    public int CardsPlayedThisTurn { get; private set; }
    public bool EndTurnBlockGranted { get; private set; }

    public void BeginCombat()
    {
        FirstAttackPlayedThisTurn = false;
        CardsPlayedThisTurn = 0;
        EndTurnBlockGranted = false;
    }

    public void BeginTurn()
    {
        FirstAttackPlayedThisTurn = false;
        CardsPlayedThisTurn = 0;
        EndTurnBlockGranted = false;
    }

    public bool CanEmpowerFirstAttack(bool isAttack) => isAttack && !FirstAttackPlayedThisTurn;

    public int CalculateFirstAttackBonusDamage(bool isAttack, int otherCardsInHand) =>
        CanEmpowerFirstAttack(isAttack) ? Math.Max(0, otherCardsInHand) * DamagePerOtherCardInHand : 0;

    public bool ObserveCardPlayed(bool isAttack)
    {
        CardsPlayedThisTurn++;
        if (isAttack && !FirstAttackPlayedThisTurn)
        {
            FirstAttackPlayedThisTurn = true;
            return true;
        }
        return false;
    }

    public bool ShouldRetainHandAtTurnEnd() => CardsPlayedThisTurn == 1;

    public bool TryClaimEndTurnBlock()
    {
        if (CardsPlayedThisTurn != 1 || EndTurnBlockGranted) return false;
        EndTurnBlockGranted = true;
        return true;
    }
}
