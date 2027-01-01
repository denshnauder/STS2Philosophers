namespace STS2Philosophers;

/// <summary>
/// Per-turn combat state for 【唱片缺口】 (AdornoNotchedRecord):
/// Each card played with a name distinct from all cards already played this turn grants 3 Vigor and 3 Stretch;
/// when you play the 4th distinctly named card in a turn, choose 1 card from your Draw Pile to add to hand (0 cost this turn).
/// </summary>
internal sealed class AdornoNotchedRecordState
{
    public const decimal VigorAmount = 3m;
    public const decimal StretchAmount = 3m;
    public const int FourthDistinctThreshold = 4;

    private HashSet<string> _seenNames = new(StringComparer.Ordinal);

    public int DistinctCount => _seenNames.Count;

    public void BeginCombat() => _seenNames.Clear();
    public void BeginTurn() => _seenNames.Clear();
    public void EndCombat() => _seenNames.Clear();

    public (bool IsNewName, bool ReachedFourth) RecordCardName(string cardNameKey)
    {
        if (string.IsNullOrEmpty(cardNameKey) || !_seenNames.Add(cardNameKey))
            return (false, false);

        return (true, _seenNames.Count == FourthDistinctThreshold);
    }

    internal AdornoNotchedRecordState Copy()
    {
        var copy = (AdornoNotchedRecordState)MemberwiseClone();
        copy._seenNames = new(_seenNames, _seenNames.Comparer);
        return copy;
    }
}
