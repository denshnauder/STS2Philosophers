using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【双面证词】 (RicoeurDoubleTestimony):
/// First Attack each turn pulls 1 Skill from draw pile to hand with -1 cost this turn;
/// first Skill each turn pulls 1 Attack from draw pile to hand with -1 cost this turn.
/// </summary>
public sealed class RicoeurDoubleTestimony : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        _discountedCardsThisTurn = new(_discountedCardsThisTurn, _discountedCardsThisTurn.Comparer);
    }

    private RicoeurDoubleTestimonyState _state = new();
    private HashSet<CardModel> _discountedCardsThisTurn = new(ReferenceEqualityComparer.Instance);

    internal IReadOnlyCollection<CardModel> DiscountedCardsThisTurn => _discountedCardsThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _discountedCardsThisTurn.Clear();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _discountedCardsThisTurn.Clear();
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
            _discountedCardsThisTurn.Clear();
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _discountedCardsThisTurn.Clear();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Card.Owner != Owner
            || Owner.PlayerCombatState is not { } combat)
        {
            return;
        }

        CardType? targetType = null;
        if (cardPlay.Card.Type == CardType.Attack && _state.TryClaimFirstAttack())
            targetType = CardType.Skill;
        else if (cardPlay.Card.Type == CardType.Skill && _state.TryClaimFirstSkill())
            targetType = CardType.Attack;

        if (targetType is null)
            return;

        CardModel? pulled = combat.DrawPile.Cards.FirstOrDefault(c => c.Type == targetType.Value);
        if (pulled is null)
            return;

        Flash();
        await CardPileCmd.Add(pulled, PileType.Hand, CardPilePosition.Bottom, this);
        if (!pulled.EnergyCost.CostsX)
            _discountedCardsThisTurn.Add(pulled);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || !_discountedCardsThisTurn.Contains(card))
        {
            return false;
        }

        modifiedCost = Math.Max(0m, cost - RicoeurDoubleTestimonyState.PulledCardCostDiscount);
        return modifiedCost != cost;
    }
}
