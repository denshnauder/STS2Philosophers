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
/// 【双人锤记】 (HegelMutualHammerMark):
/// The first time each turn you play 2 consecutive differently-named Attacks,
/// play the 2nd Attack an extra time and apply 2 Vulnerable to the target.
/// </summary>
public sealed class HegelMutualHammerMark : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private HegelMutualHammerMarkState _state = new();
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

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
        if (!IsMutable || Owner is null || card.Owner != Owner || card.Type != CardType.Attack)
            return playCount;
        if (_state.WouldTriggerOnNextAttack(card.Id.Entry))
            return playCount + 1;
        return playCount;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner)) return;
        if (cardPlay.IsAutoPlay || !cardPlay.IsFirstInSeries) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (cardPlay.Card.Type != CardType.Attack)
        {
            _state.ObserveNonAttack();
            return;
        }

        if (!_state.ObserveAttack(cardPlay.Card.Id.Entry)) return;

        Flash();
        Creature? target = cardPlay.Target is { IsEnemy: true, IsAlive: true } t
            ? t
            : Owner.Creature.CombatState?.Enemies.FirstOrDefault(e => e.IsAlive);
        if (target is not null)
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                target,
                HegelMutualHammerMarkState.VulnerableAmount,
                Owner.Creature,
                cardPlay.Card);
        }
    }
}
