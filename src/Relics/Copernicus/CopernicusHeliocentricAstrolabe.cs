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
/// 【日心星盘】 (CopernicusHeliocentricAstrolabe):
/// The first time each turn you play a Power or a card costing 2 or more,
/// gain 1 Energy and reduce the cost of all other cards in your Hand by 1 this turn
/// (up to 3 times per combat).
/// </summary>
public sealed class CopernicusHeliocentricAstrolabe : RelicModel
{
    private CopernicusHeliocentricAstrolabeState _state = new();
    private HashSet<CardPlay>? _callbacks;
    private HashSet<CardModel>? _discountedThisTurn;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
        if (_discountedThisTurn is not null) _discountedThisTurn = new(_discountedThisTurn, _discountedThisTurn.Comparer);
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_question_cup_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    public override bool ShowCounter => CombatManager.Instance.IsInProgress;

    public override int DisplayAmount => _state.TriggersRemaining;

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        _discountedThisTurn = null;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        _discountedThisTurn = null;
        InvokeDisplayAmountChanged();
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
            _callbacks = null;
            _discountedThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner) || cardPlay.IsAutoPlay)
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        bool isPower = cardPlay.Card.Type == CardType.Power;
        bool isHighCost = cardPlay.Resources.EnergyValue >= 2
            || (!cardPlay.Card.EnergyCost.CostsX && cardPlay.Card.EnergyCost.Canonical >= 2);
        if (!isPower && !isHighCost) return;

        if (!_state.TryTrigger()) return;

        Flash();
        InvokeDisplayAmountChanged();
        await PlayerCmd.GainEnergy(CopernicusHeliocentricAstrolabeState.EnergyReward, Owner);

        if (Owner.PlayerCombatState?.Hand.Cards is { } hand)
        {
            _discountedThisTurn ??= new(ReferenceEqualityComparer.Instance);
            foreach (CardModel card in hand)
            {
                if (!ReferenceEquals(card, cardPlay.Card) && !card.EnergyCost.CostsX)
                    _discountedThisTurn.Add(card);
            }
        }
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _discountedThisTurn is null || !_discountedThisTurn.Contains(card))
            return false;
        modifiedCost = Math.Max(0m, cost - CopernicusHeliocentricAstrolabeState.CostReduction);
        return modifiedCost != cost;
    }
}
