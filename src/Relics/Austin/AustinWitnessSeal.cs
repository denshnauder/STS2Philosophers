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
/// 【见证封签】 (AustinWitnessSeal):
/// The first 2 Power cards you play each combat are played an additional time.
/// The first time each turn you play a card with Exhaust, Retain, or Innate,
/// gain 1 Buffer (up to 3 times per combat) and draw 2 cards.
/// </summary>
public sealed class AustinWitnessSeal : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private AustinWitnessSealState _state = new();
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
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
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
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (!IsMutable || Owner is null || card.Owner != Owner || card.Type != CardType.Power)
            return playCount;
        return _state.CanReplayNextPower() ? playCount + 1 : playCount;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        if (cardPlay.Card.Type == CardType.Power && cardPlay.IsFirstInSeries)
        {
            if (_state.ObservePowerPlayed())
                Flash();
        }

        bool hasKeyword = cardPlay.Card.Keywords.Contains(CardKeyword.Exhaust)
            || cardPlay.Card.Keywords.Contains(CardKeyword.Retain)
            || cardPlay.Card.Keywords.Contains(CardKeyword.Innate)
            || cardPlay.Card.ShouldRetainThisTurn;

        var (triggered, grantsBuffer) = _state.TryClaimKeywordTurnTrigger(hasKeyword);
        if (!triggered)
            return;

        Flash();
        if (grantsBuffer)
        {
            await PowerCmd.Apply<BufferPower>(
                choiceContext,
                Owner.Creature,
                1m,
                Owner.Creature,
                null);
        }
        await CardPileCmd.Draw(choiceContext, AustinWitnessSealState.KeywordDrawCount, Owner);
    }
}
