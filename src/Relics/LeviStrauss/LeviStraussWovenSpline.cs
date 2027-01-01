using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【编纹样条】 (LeviStraussWovenSpline):
/// At the start of each turn, swap the costs of the highest-cost and lowest-cost
/// non-X cards in your hand for this turn. Whenever you play a card whose cost
/// was swapped this way, gain 4 Stretch and 2 Regen.
/// </summary>
public sealed class LeviStraussWovenSpline : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_swappedCostsThisTurn is not null) _swappedCostsThisTurn = new(_swappedCostsThisTurn, _swappedCostsThisTurn.Comparer);
        if (_swappedCardsThisTurn is not null) _swappedCardsThisTurn = new(_swappedCardsThisTurn, _swappedCardsThisTurn.Comparer);
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private LeviStraussWovenSplineState _state = new();
    private Dictionary<CardModel, decimal>? _swappedCostsThisTurn;
    private HashSet<CardModel>? _swappedCardsThisTurn;
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/aristotle_category_tablet_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _swappedCostsThisTurn = null;
        _swappedCardsThisTurn = null;
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _swappedCostsThisTurn = null;
        _swappedCardsThisTurn = null;
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _state.BeginTurn();
            _swappedCostsThisTurn = null;
            _swappedCardsThisTurn = null;
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat
            || !_state.TryClaimTurnSwap())
        {
            return Task.CompletedTask;
        }

        List<CardModel> nonX = combat.Hand.Cards
            .Where(c => !c.EnergyCost.CostsX && c.EnergyCost.GetWithModifiers(CostModifiers.None) >= 0)
            .ToList();
        if (nonX.Count < 2)
            return Task.CompletedTask;

        CardModel highest = nonX[0];
        int highestCost = highest.EnergyCost.GetWithModifiers(CostModifiers.None);
        for (int i = 1; i < nonX.Count; i++)
        {
            int c = nonX[i].EnergyCost.GetWithModifiers(CostModifiers.None);
            if (c > highestCost)
            {
                highest = nonX[i];
                highestCost = c;
            }
        }

        CardModel lowest = nonX.First(c => !ReferenceEquals(c, highest));
        int lowestCost = lowest.EnergyCost.GetWithModifiers(CostModifiers.None);
        foreach (CardModel card in nonX)
        {
            if (ReferenceEquals(card, highest)) continue;
            int c = card.EnergyCost.GetWithModifiers(CostModifiers.None);
            if (c < lowestCost)
            {
                lowest = card;
                lowestCost = c;
            }
        }

        _swappedCostsThisTurn = new(ReferenceEqualityComparer.Instance)
        {
            [highest] = lowestCost,
            [lowest] = highestCost,
        };
        _swappedCardsThisTurn = new(ReferenceEqualityComparer.Instance)
        {
            highest,
            lowest,
        };
        Flash();
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        if (_swappedCardsThisTurn is null || !_swappedCardsThisTurn.Contains(cardPlay.Card))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        Flash();
        await PowerCmd.Apply<StretchPower>(
            choiceContext,
            Owner.Creature,
            LeviStraussWovenSplineState.PlayedStretchAmount,
            Owner.Creature,
            null);
        await PowerCmd.Apply<RegenPower>(
            choiceContext,
            Owner.Creature,
            LeviStraussWovenSplineState.PlayedRegenAmount,
            Owner.Creature,
            null);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _swappedCostsThisTurn is null || !_swappedCostsThisTurn.TryGetValue(card, out decimal swapped))
        {
            return false;
        }
        modifiedCost = swapped;
        return modifiedCost != cost;
    }
}
