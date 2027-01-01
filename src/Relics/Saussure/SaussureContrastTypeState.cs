namespace STS2Philosophers;

internal sealed class SaussureContrastTypeState
{
    internal SaussureContrastTypeState CopyForRelic() => (SaussureContrastTypeState)MemberwiseClone();

    private bool _triggeredThisTurn;
    private bool _hasPrev;
    private int _prevType;
    private string _prevCardId = string.Empty;

    public bool TriggeredThisTurn => _triggeredThisTurn;

    public void BeginCombat()
    {
        _triggeredThisTurn = false;
        _hasPrev = false;
        _prevCardId = string.Empty;
    }

    public void BeginTurn()
    {
        _triggeredThisTurn = false;
        _hasPrev = false;
        _prevCardId = string.Empty;
    }

    public bool ObserveCardPlayed(int cardType, string cardId)
    {
        if (string.IsNullOrEmpty(cardId))
            return false;

        bool matched = !_triggeredThisTurn
            && _hasPrev
            && _prevType == cardType
            && !string.Equals(_prevCardId, cardId, StringComparison.Ordinal);

        _hasPrev = true;
        _prevType = cardType;
        _prevCardId = cardId;

        if (!matched)
            return false;

        _triggeredThisTurn = true;
        return true;
    }
}
