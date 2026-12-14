using MegaCrit.Sts2.Core.Models;

namespace STS2Philosophers;

public enum MontesquieuCharterVariant
{
    Division = 0,  // 分掌 (Act 2 Page B)
    Interlock = 1, // 互锁 (Act 1 Page B / Act 2 Page C)
}

internal struct MontesquieuThreeCabinetCharterState
{
    public const int InterlockArtifactAmount = 2;
    public const int InterlockMaxTriggersPerCombat = 2;
    public const int InterlockEnergyReward = 1;
    public const int InterlockDrawReward = 2;
    public const int InterlockWeakAmount = 1;

    private CardModel? _discountedAttack;
    private CardModel? _discountedSkill;

    public int LastEvaluatedTurn { get; private set; }
    public bool CombatArtifactGranted { get; private set; }
    public int InterlockTriggersThisCombat { get; private set; }

    public void BeginCombat()
    {
        LastEvaluatedTurn = 0;
        CombatArtifactGranted = false;
        InterlockTriggersThisCombat = 0;
        _discountedAttack = null;
        _discountedSkill = null;
    }

    public bool TryClaimCombatStartArtifact()
    {
        if (CombatArtifactGranted) return false;
        CombatArtifactGranted = true;
        return true;
    }

    public bool TryConsumeInterlockTrigger()
    {
        if (InterlockTriggersThisCombat >= InterlockMaxTriggersPerCombat) return false;
        InterlockTriggersThisCombat++;
        return true;
    }

    public bool TryBeginDivisionTurn(int turnNumber)
    {
        if (turnNumber <= 0 || turnNumber <= LastEvaluatedTurn) return false;
        LastEvaluatedTurn = turnNumber;
        _discountedAttack = null;
        _discountedSkill = null;
        return true;
    }

    public void SetDivisionDiscounts(CardModel attackCard, CardModel skillCard)
    {
        _discountedAttack = attackCard;
        _discountedSkill = skillCard;
    }

    public void ClearTurnDiscounts()
    {
        _discountedAttack = null;
        _discountedSkill = null;
    }

    public bool IsDiscountedForTurn(int turnNumber, CardModel card) =>
        turnNumber > 0
        && turnNumber == LastEvaluatedTurn
        && (ReferenceEquals(_discountedAttack, card) || ReferenceEquals(_discountedSkill, card));

    public void RestoreLastEvaluatedTurn(int turnNumber)
    {
        LastEvaluatedTurn = Math.Max(0, turnNumber);
    }

    public void RestoreCombatArtifactGranted(bool granted)
    {
        CombatArtifactGranted = granted;
    }

    public void RestoreInterlockTriggersThisCombat(int count)
    {
        InterlockTriggersThisCombat = Math.Clamp(count, 0, InterlockMaxTriggersPerCombat);
    }

    public void EndCombat()
    {
        BeginCombat();
    }
}
