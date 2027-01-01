using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【斜面量尺】 (GalileoInclinedRuler):
/// Each consecutive Attack you play this turn deals +4 additional damage over the previous one.
/// The first time you play your 3rd Attack each turn, gain 8 Stretch.
/// </summary>
public sealed class GalileoInclinedRuler : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private GalileoInclinedRulerState _state = new();
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_question_cup_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    public override bool ShowCounter => CombatManager.Instance.IsInProgress;

    public override int DisplayAmount => _state.CurrentBonusDamage;

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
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
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(dealer, Owner.Creature))
            return 0m;
        if (cardSource is null || cardSource.Type != CardType.Attack)
            return 0m;
        return _state.CurrentBonusDamage;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner) || cardPlay.IsAutoPlay)
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        bool grantStretch = _state.ObserveCardPlayed(cardPlay.Card.Type == CardType.Attack);
        InvokeDisplayAmountChanged();
        if (grantStretch)
        {
            Flash();
            await PowerCmd.Apply<StretchPower>(
                choiceContext,
                Owner.Creature,
                GalileoInclinedRulerState.ThirdAttackStretchReward,
                Owner.Creature,
                null);
        }
    }
}
