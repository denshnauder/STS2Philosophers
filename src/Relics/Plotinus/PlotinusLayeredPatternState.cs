using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace STS2Philosophers;

/// <summary>
/// Pure combat state for 【叠合的图样】 (PlotinusLayeredPattern):
/// First time each turn you play Skill -> Attack -> Skill in sequence,
/// create a 0-cost Upgraded Exhaust copy of the highest-cost card among those 3 in hand,
/// and gain 6 Block.
/// </summary>
internal sealed class PlotinusLayeredPatternState
{
    internal PlotinusLayeredPatternState CopyForRelic() => (PlotinusLayeredPatternState)MemberwiseClone();

    public const decimal SequenceBlock = 6m;

    public bool TriggeredThisTurn { get; private set; }
    public CardModel? FirstSkill { get; private set; }
    public CardModel? SecondAttack { get; private set; }

    public void BeginCombat() => BeginTurn();

    public void BeginTurn()
    {
        TriggeredThisTurn = false;
        FirstSkill = null;
        SecondAttack = null;
    }

    public bool ObserveCardPlayed(CardModel card, out CardModel? highestCostCard)
    {
        highestCostCard = null;
        if (TriggeredThisTurn) return false;

        if (card.Type == CardType.Skill)
        {
            if (FirstSkill is not null && SecondAttack is not null)
            {
                TriggeredThisTurn = true;
                highestCostCard = PickHighestCost(FirstSkill, SecondAttack, card);
                FirstSkill = null;
                SecondAttack = null;
                return true;
            }
            FirstSkill = card;
            SecondAttack = null;
            return false;
        }

        if (card.Type == CardType.Attack)
        {
            if (FirstSkill is not null && SecondAttack is null)
            {
                SecondAttack = card;
                return false;
            }
        }

        FirstSkill = null;
        SecondAttack = null;
        return false;
    }

    private static CardModel PickHighestCost(CardModel a, CardModel b, CardModel c)
    {
        int costA = BaseCost(a);
        int costB = BaseCost(b);
        int costC = BaseCost(c);
        CardModel best = a;
        int bestCost = costA;
        if (costB > bestCost) { best = b; bestCost = costB; }
        if (costC > bestCost) { best = c; }
        return best;
    }

    private static int BaseCost(CardModel card) =>
        card.EnergyCost.CostsX ? 0 : Math.Max(0, card.EnergyCost.Canonical);
}
