namespace STS2Philosophers;

internal sealed class ArendtBlankSeatState
{
    internal ArendtBlankSeatState CopyForRelic()
    {
        var copy = (ArendtBlankSeatState)MemberwiseClone();
        copy._distinctCardIdsThisTurn = new(_distinctCardIdsThisTurn, _distinctCardIdsThisTurn.Comparer);
        return copy;
    }

    public const int ThirdDistinctThreshold = 3;
    public const int FifthDistinctThreshold = 5;
    public const int ThirdDistinctEnergy = 1;
    public const int ThirdDistinctDraw = 2;
    public const int ThirdDistinctBlock = 10;

    private HashSet<string> _distinctCardIdsThisTurn = new(StringComparer.Ordinal);

    public int DistinctCountThisTurn => _distinctCardIdsThisTurn.Count;
    public bool ThirdRewardTriggered { get; private set; }
    public bool FifthRewardTriggered { get; private set; }

    public void BeginCombat()
    {
        _distinctCardIdsThisTurn.Clear();
        ThirdRewardTriggered = false;
        FifthRewardTriggered = false;
    }

    public void BeginTurn()
    {
        _distinctCardIdsThisTurn.Clear();
        ThirdRewardTriggered = false;
        FifthRewardTriggered = false;
    }

    public void ObservePlayedCard(string cardIdEntry, out bool triggerThird, out bool triggerFifth)
    {
        triggerThird = false;
        triggerFifth = false;
        if (string.IsNullOrWhiteSpace(cardIdEntry)) return;
        if (!_distinctCardIdsThisTurn.Add(cardIdEntry)) return;

        if (_distinctCardIdsThisTurn.Count == ThirdDistinctThreshold && !ThirdRewardTriggered)
        {
            ThirdRewardTriggered = true;
            triggerThird = true;
        }
        else if (_distinctCardIdsThisTurn.Count == FifthDistinctThreshold && !FifthRewardTriggered)
        {
            FifthRewardTriggered = true;
            triggerFifth = true;
        }
    }
}
