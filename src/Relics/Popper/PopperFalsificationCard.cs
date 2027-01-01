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
/// 【负重试验牌】 (PopperFalsificationCard):
/// The first time you play an Attack each turn, if the target still has Block or HP > 50%,
/// add a temporary upgraded copy of that card to your Hand (costs 0 this turn, Exhausts when played).
/// </summary>
public sealed class PopperFalsificationCard : RelicModel
{
    private PopperFalsificationCardState _state = new();
    private HashSet<CardPlay>? _callbacks;
    private CardModel? _freeCopyThisTurn;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_question_cup_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        _freeCopyThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        _freeCopyThisTurn = null;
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
            _freeCopyThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner) || cardPlay.IsAutoPlay)
            return;
        if (cardPlay.Card.Type != CardType.Attack) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;
        if (!_state.TryClaimFirstAttack()) return;

        if (Owner.Creature.CombatState is not { } combatState) return;
        Creature? target = cardPlay.Target is { IsEnemy: true } t
            ? t
            : combatState.Enemies.FirstOrDefault(e => e.IsAlive);
        if (target is null || !target.IsAlive) return;

        bool hasBlockOrHighHp = target.Block > 0 || target.CurrentHp * 2 > target.MaxHp;
        if (!hasBlockOrHighHp) return;

        Flash();
        CardModel copy = combatState.CreateCard(cardPlay.Card.CanonicalInstance, Owner);
        if (copy.IsUpgradable)
            CardCmd.Upgrade(copy);
        CardCmd.ApplyKeyword(copy, CardKeyword.Exhaust);
        await CardPileCmd.Add(copy, PileType.Hand, CardPilePosition.Bottom, this);
        if (!copy.EnergyCost.CostsX)
            _freeCopyThisTurn = copy;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeCopyThisTurn is null || !ReferenceEquals(card, _freeCopyThisTurn))
            return false;
        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
