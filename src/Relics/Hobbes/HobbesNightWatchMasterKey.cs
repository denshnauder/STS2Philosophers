using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【夜巡总钥】 (HobbesNightWatchMasterKey):
/// The first time each turn you play an Attack, it deals +6 damage for each other card in your hand and ignores target Block.
/// At the end of your turn, if you played exactly 1 card this turn, retain your entire hand and gain 15 Block.
/// </summary>
public sealed class HobbesNightWatchMasterKey : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private HobbesNightWatchMasterKeyState _state = new();
    private HashSet<CardPlay>? _callbacks;
    private CardPlay? _activeFirstAttackPlay;
    private CardModel? _activeFirstAttackCard;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        _activeFirstAttackPlay = null;
        _activeFirstAttackCard = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        _activeFirstAttackPlay = null;
        _activeFirstAttackCard = null;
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
            _activeFirstAttackPlay = null;
            _activeFirstAttackCard = null;
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner) return Task.CompletedTask;
        if (_state.CanEmpowerFirstAttack(cardPlay.Card.Type == CardType.Attack))
        {
            _activeFirstAttackPlay = cardPlay;
            _activeFirstAttackCard = cardPlay.Card;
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
        if (!IsMutable || Owner is null || dealer != Owner.Creature
            || cardSource is not { Type: CardType.Attack } || cardSource.Owner != Owner)
            return 0m;
        if (!IsEmpoweredFirstAttack(cardSource, cardPlay))
            return 0m;
        int otherCards = CountOtherCardsInHand(cardSource);
        return otherCards * HobbesNightWatchMasterKeyState.DamagePerOtherCardInHand;
    }

    internal bool ShouldBypassBlock(CardModel? cardSource, CardPlay? cardPlay) =>
        IsMutable && Owner is not null && cardSource is { Type: CardType.Attack } && cardSource.Owner == Owner
        && IsEmpoweredFirstAttack(cardSource, cardPlay);

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner) return Task.CompletedTask;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return Task.CompletedTask;

        if (_state.ObserveCardPlayed(cardPlay.Card.Type == CardType.Attack))
            Flash();

        if (ReferenceEquals(cardPlay, _activeFirstAttackPlay) || ReferenceEquals(cardPlay.Card, _activeFirstAttackCard))
        {
            _activeFirstAttackPlay = null;
            _activeFirstAttackCard = null;
        }
        return Task.CompletedTask;
    }

    public override bool ShouldFlush(Player player)
    {
        if (IsMutable && Owner is not null && player == Owner && _state.ShouldRetainHandAtTurnEnd())
            return false;
        return base.ShouldFlush(player);
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || player != Owner) return;
        if (!_state.TryClaimEndTurnBlock()) return;

        Flash();
        await CreatureCmd.GainBlock(
            Owner.Creature,
            HobbesNightWatchMasterKeyState.EndTurnBlockReward,
            ValueProp.Unpowered,
            cardPlay: null,
            fast: true);
    }

    private bool IsEmpoweredFirstAttack(CardModel cardSource, CardPlay? cardPlay) =>
        _state.CanEmpowerFirstAttack(cardSource.Type == CardType.Attack)
        || (_activeFirstAttackPlay is not null && ReferenceEquals(cardPlay, _activeFirstAttackPlay))
        || (_activeFirstAttackCard is not null && ReferenceEquals(cardSource, _activeFirstAttackCard));

    private int CountOtherCardsInHand(CardModel cardSource)
    {
        var hand = Owner?.PlayerCombatState?.Hand.Cards;
        if (hand is null) return 0;
        int count = 0;
        foreach (CardModel card in hand)
        {
            if (!ReferenceEquals(card, cardSource))
                count++;
        }
        return count;
    }
}
