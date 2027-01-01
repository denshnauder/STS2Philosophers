namespace STS2Philosophers;

/// <summary>
/// Combat state for 【三栏观察册】 (ComteThreeColumnJournal):
/// In combat, whenever you complete playing 1 Attack, 1 Skill, and 1 Power (repeatable, resets on completion),
/// gain 1 Energy, draw 2 cards, gain 3 Regen, and put 1 chosen card from your Discard Pile on top of your Draw Pile.
/// </summary>
internal sealed class ComteThreeColumnJournalState
{
    public const decimal EnergyAmount = 1m;
    public const decimal DrawAmount = 2m;
    public const decimal RegenAmount = 3m;

    public bool HasAttack { get; private set; }
    public bool HasSkill { get; private set; }
    public bool HasPower { get; private set; }

    public int CompletedColumns => (HasAttack ? 1 : 0) + (HasSkill ? 1 : 0) + (HasPower ? 1 : 0);

    public void BeginCombat() => Reset();
    public void EndCombat() => Reset();

    private void Reset()
    {
        HasAttack = false;
        HasSkill = false;
        HasPower = false;
    }

    public bool ObserveCardType(bool isAttack, bool isSkill, bool isPower)
    {
        if (isAttack) HasAttack = true;
        else if (isSkill) HasSkill = true;
        else if (isPower) HasPower = true;
        else return false;

        if (HasAttack && HasSkill && HasPower)
        {
            Reset();
            return true;
        }
        return false;
    }

    internal ComteThreeColumnJournalState Copy() => (ComteThreeColumnJournalState)MemberwiseClone();
}
