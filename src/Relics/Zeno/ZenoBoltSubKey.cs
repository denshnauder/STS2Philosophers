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
    private ZenoBoltSubKeyTurnState? _turnState;
    private string? _invalidPayload;
    private HashSet<CardPlay>? _callbacks;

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
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && Owner.PlayerCombatState is { } combat)
        {
            _turnState?.ResetForTurn(combat.TurnNumber);
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _turnState = null;
        _callbacks = null;
        return Task.CompletedTask;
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
        if (!_turnState.Observe(combat.TurnNumber, cardPlay.Card)) return;

        // Return the exact played card instance from DiscardPile to Hand if present,
        // mark it 0-cost for this turn, and grant 6 Block.
        CardModel target = cardPlay.Card;
        if (target.Pile?.Type == PileType.Discard)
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
