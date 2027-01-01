using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【双盘怀表】 (LeibnizTwinPocketWatch):
/// Whenever you play a cumulative 3 Attacks and 3 Skills in combat (resets when both dials fill),
/// return 1 Attack and 1 Skill from your Discard Pile to your Hand, reduce their cost by 1 this turn,
/// and gain 4 Plating.
/// </summary>
public sealed class LeibnizTwinPocketWatch : RelicModel
{
    private LeibnizTwinPocketWatchState _state = new();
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

    public override string PackedIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/heraclitus_lyre_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    public override bool ShowCounter => CombatManager.Instance.IsInProgress;

    public override int DisplayAmount => _state.AttacksPlayed + _state.SkillsPlayed;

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
            _callbacks = null;
            _discountedThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner)) return;
        if (cardPlay.IsAutoPlay) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        bool isAttack = cardPlay.Card.Type == CardType.Attack;
        bool isSkill = cardPlay.Card.Type == CardType.Skill;
        if (!isAttack && !isSkill) return;

        bool triggered = _state.ObserveCardPlayed(isAttack, isSkill);
        InvokeDisplayAmountChanged();
        if (!triggered) return;

        Flash();
        if (Owner.PlayerCombatState is { } combatState)
        {
            CardModel[] discardAttacks = combatState.DiscardPile.Cards
                .Where(c => c.Type == CardType.Attack)
                .ToArray();
            CardModel[] discardSkills = combatState.DiscardPile.Cards
                .Where(c => c.Type == CardType.Skill)
                .ToArray();

            List<CardModel> retrieved = [];
            if (discardAttacks.Length > 0)
            {
                CardModel? chosenAttack = Owner.RunState.Rng.CombatCardSelection.NextItem(discardAttacks);
                if (chosenAttack is not null) retrieved.Add(chosenAttack);
            }
            if (discardSkills.Length > 0)
            {
                CardModel? chosenSkill = Owner.RunState.Rng.CombatCardSelection.NextItem(discardSkills);
                if (chosenSkill is not null) retrieved.Add(chosenSkill);
            }

            if (retrieved.Count > 0)
            {
                _discountedThisTurn ??= new(ReferenceEqualityComparer.Instance);
                foreach (CardModel card in retrieved)
                {
                    await CardPileCmd.Add(card, PileType.Hand);
                    if (!card.EnergyCost.CostsX)
                        _discountedThisTurn.Add(card);
                }
            }
        }

        await PowerCmd.Apply<PlatingPower>(
            choiceContext,
            Owner.Creature,
            LeibnizTwinPocketWatchState.PlatingReward,
            Owner.Creature,
            null);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _discountedThisTurn is null || !_discountedThisTurn.Contains(card))
            return false;
        modifiedCost = Math.Max(0m, cost - LeibnizTwinPocketWatchState.CostReduction);
        return modifiedCost != cost;
    }
}
