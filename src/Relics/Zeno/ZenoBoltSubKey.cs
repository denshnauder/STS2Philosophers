using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class ZenoBoltSubKey : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        if (_turnState is not null && ZenoBoltSubKeyTurnState.TryRestore(_turnState.Encode(), out var copy_turnState))
            _turnState = copy_turnState;
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private ZenoBoltSubKeyTurnState? _turnState;
    private string? _invalidPayload;
    private HashSet<CardPlay>? _callbacks;
    private CardModel? _preparedReturnCard;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string BoltSubKeyTurnPayload
    {
        get => _invalidPayload ?? _turnState?.Encode() ?? string.Empty;
        private set
        {
            AssertMutable();
            if (_invalidPayload is not null) return;
            if (ZenoBoltSubKeyTurnState.TryRestore(value, out var restored)) _turnState = restored;
            else _invalidPayload = value;
        }
    }

    public override Task BeforeCombatStart()
    {
        _turnState = null;
        _callbacks = null;
        _preparedReturnCard = null;
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && Owner.PlayerCombatState is { } combat)
        {
            _turnState?.ResetForTurn(combat.TurnNumber);
            _callbacks = null;
            _preparedReturnCard = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _turnState = null;
        _callbacks = null;
        _preparedReturnCard = null;
        return Task.CompletedTask;
    }

    public override CardLocation ModifyCardPlayResultLocation(
        CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (!IsMutable || Owner is null || card.Owner != Owner || isAutoPlay
            || _invalidPayload is not null
            || cardLocation.pileType != PileType.Discard
            || Owner.PlayerCombatState is not { } combat
            || _turnState?.WouldTrigger(combat.TurnNumber, card) != true)
        {
            return cardLocation;
        }

        _preparedReturnCard = card;
        return cardLocation with { pileType = PileType.Hand };
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _invalidPayload is not null
            || Owner.PlayerCombatState is not { } combat
            || _turnState?.IsZeroCostForTurn(combat.TurnNumber, card) != true)
            return false;
        modifiedCost = 0m;
        return modifiedCost != cost;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner || cardPlay.IsAutoPlay
            || _invalidPayload is not null
            || Owner.PlayerCombatState is not { } combat)
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        _turnState ??= new();
        if (!_turnState.Observe(combat.TurnNumber, cardPlay.Card))
        {
            if (ReferenceEquals(_preparedReturnCard, cardPlay.Card))
                _preparedReturnCard = null;
            return;
        }

        // In real STS2 OnPlayWrapper execution, AfterCardPlayed runs while the card
        // is still in PlayPile; ModifyCardPlayResultLocation already redirected a
        // Discard-bound card to Hand, so we mark that exact card 0-cost for this turn.
        CardModel target = cardPlay.Card;
        bool redirectedToHand = ReferenceEquals(_preparedReturnCard, target);
        _preparedReturnCard = null;
        if (redirectedToHand)
        {
            _turnState.MarkReturned(target);
        }
        else if (target.Pile?.Type == PileType.Discard)
        {
            await CardPileCmd.Add(target, PileType.Hand, CardPilePosition.Bottom, this);
            _turnState.MarkReturned(target);
        }
        else
        {
            _turnState.MarkReturned(null);
        }

        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, ZenoBoltSubKeyTurnState.BlockReward,
            ValueProp.Unpowered, cardPlay: null, fast: true);
    }
}
