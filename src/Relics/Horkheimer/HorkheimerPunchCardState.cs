namespace STS2Philosophers;

/// <summary>
/// Per-turn combat state for 【工时打孔卡】 (HorkheimerPunchCard):
/// At the end of each turn, if you have any unplayed Attack or Skill in hand,
/// randomly upgrade 1 of them for this combat, Retain it, and gain 5 Plating.
/// </summary>
internal sealed class HorkheimerPunchCardState
{
    public const decimal PlatingAmount = 5m;

    public bool TriggeredThisTurn { get; private set; }

    public void BeginCombat() => TriggeredThisTurn = false;
    public void BeginTurn() => TriggeredThisTurn = false;
    public void EndCombat() => TriggeredThisTurn = false;

    public bool TryClaimTurnEnd()
    {
        if (TriggeredThisTurn) return false;
        TriggeredThisTurn = true;
        return true;
    }

    internal HorkheimerPunchCardState Copy() => (HorkheimerPunchCardState)MemberwiseClone();
}
