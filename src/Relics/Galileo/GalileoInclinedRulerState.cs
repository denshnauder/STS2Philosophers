namespace STS2Philosophers;

internal sealed class GalileoInclinedRulerState
{
    internal GalileoInclinedRulerState CopyForRelic() => (GalileoInclinedRulerState)MemberwiseClone();

    public const int DamageStepPerConsecutiveAttack = 4;
    public const int ThirdAttackStretchReward = 8;

    public int ConsecutiveAttacks { get; private set; }
    public int AttacksThisTurn { get; private set; }
    public bool ThirdAttackStretchClaimed { get; private set; }

    public void BeginCombat()
    {
        ConsecutiveAttacks = 0;
        AttacksThisTurn = 0;
        ThirdAttackStretchClaimed = false;
    }

    public void BeginTurn()
    {
        ConsecutiveAttacks = 0;
        AttacksThisTurn = 0;
        ThirdAttackStretchClaimed = false;
    }

    public int CurrentBonusDamage => ConsecutiveAttacks * DamageStepPerConsecutiveAttack;

    public bool ObserveCardPlayed(bool isAttack)
    {
        if (!isAttack)
        {
            ConsecutiveAttacks = 0;
            return false;
        }
        ConsecutiveAttacks++;
        AttacksThisTurn++;
        if (!ThirdAttackStretchClaimed && AttacksThisTurn >= 3)
        {
            ThirdAttackStretchClaimed = true;
            return true;
        }
        return false;
    }
}
