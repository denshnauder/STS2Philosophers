using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.FreePlay;

namespace STS2Philosophers;

/// <summary>
/// 【守诺印蜡】 (AugustinePromiseWax):
/// At the start of each combat, choose 1 card in hand to seal into the wax and gain 12 Block.
/// At the start of the next turn, add that card to your hand, upgrade it for this combat, and set its cost to 0 for this turn.
/// </summary>
public sealed class AugustinePromiseWax : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private AugustinePromiseWaxState _state = new();
    private string _waxCombatPayload = string.Empty;
    private string? _invalidPayload;
    private CardModel? _sealedCard;
    private CardModel? _returnedCard;

    [SavedProperty]
    public string WaxCombatPayload
    {
        get => _invalidPayload ?? _waxCombatPayload;
        set
        {
            AssertMutable();
            if (AugustinePromiseWaxState.TryDecode(value, out AugustinePromiseWaxState decoded))
            {
                _state = decoded;
                _waxCombatPayload = value ?? string.Empty;
                _invalidPayload = null;
            }
            else
            {
                _state = new AugustinePromiseWaxState();
                _invalidPayload = value;
            }
        }
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        ResetCombatTracking();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        ResetCombatTracking();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature)
            && Owner.PlayerCombatState is { } combat
            && !_state.IsReturnedCardFreeOnTurn(combat.TurnNumber))
        {
            _returnedCard = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || player != Owner || _invalidPayload is not null) return;
        await HandleTurnStartAsync(choiceContext);
    }

    internal async Task HandleTurnStartAsync(PlayerChoiceContext choiceContext, CardModel? preselectedCard = null)
    {
        if (!IsMutable || Owner is null || _invalidPayload is not null
            || Owner.PlayerCombatState is not { } combat) return;

        int turnNumber = Math.Max(1, combat.TurnNumber);

        // Turn 1 (combat opening): seal 1 card from hand into wax and gain 12 Block.
        if (!_state.CombatOpened)
        {
            var hand = combat.Hand.Cards;
            CardModel? selected = null;
            if (preselectedCard is not null && hand.Contains(preselectedCard))
            {
                selected = preselectedCard;
            }
            else if (hand.Count > 0)
            {
                var prefs = new CardSelectorPrefs(
                    new LocString("relics", "AUGUSTINE_PROMISE_WAX.selectionPrompt"), 1, 1);
                selected = (await CardSelectCmd.FromHand(choiceContext, Owner, prefs, null, this)).FirstOrDefault();
            }

            if (selected is not null)
            {
                selected.Pile?.RemoveInternal(selected, silent: true);
                _sealedCard = selected;
                _state.TryMarkSealed(turnNumber, selected.Id.Entry, selected.CurrentUpgradeLevel);
            }
            else
            {
                _sealedCard = null;
                _state.TryMarkOpenedWithoutSeal(turnNumber);
            }

            PersistState();
            Flash();
            await CreatureCmd.GainBlock(
                Owner.Creature,
                AugustinePromiseWaxState.BlockReward,
                ValueProp.Unpowered,
                cardPlay: null,
                fast: true);
            return;
        }

        // Next turn: return the exact sealed card to hand, upgrade it for this combat, and set its cost to 0 for this turn only.
        if (_state.ShouldReturnOnTurn(turnNumber))
        {
            CardModel? toReturn = _sealedCard;
            _sealedCard = null;

            if (toReturn is null && !string.IsNullOrWhiteSpace(_state.SealedCardId)
                && Owner.Creature.CombatState is CombatState combatState)
            {
                toReturn = TryRecreateSealedCard(combatState, Owner, _state.SealedCardId, _state.SealedCardUpgradeLevel);
            }

            _state.TryMarkReturned(turnNumber);
            PersistState();

            if (toReturn is not null)
            {
                if (toReturn.IsUpgradable)
                    CardCmd.Upgrade(toReturn);
                await CardPileCmd.Add(toReturn, PileType.Hand, CardPilePosition.Bottom, this);
                toReturn.SetToFreeForRestOfTurn();
                _returnedCard = toReturn;
                Flash();
            }
        }
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _invalidPayload is not null
            || Owner.PlayerCombatState is not { } combat
            || _returnedCard is null || !ReferenceEquals(card, _returnedCard)
            || !_state.IsReturnedCardFreeOnTurn(combat.TurnNumber))
            return false;

        modifiedCost = 0m;
        return modifiedCost != cost;
    }

    private void ResetCombatTracking()
    {
        _state.Reset();
        _waxCombatPayload = string.Empty;
        _invalidPayload = null;
        _sealedCard = null;
        _returnedCard = null;
    }

    private void PersistState()
    {
        _waxCombatPayload = _state.Encode();
    }

    private static CardModel? TryRecreateSealedCard(CombatState combatState, Player owner, string cardEntry, int upgradeLevel)
    {
        try
        {
            var id = new ModelId("CARD", cardEntry);
            CardModel canonical = ModelDb.GetById<CardModel>(id);
            CardModel card = combatState.CreateCard(canonical, owner);
            for (int i = 0; i < upgradeLevel && card.IsUpgradable; i++)
                CardCmd.Upgrade(card);
            return card;
        }
        catch
        {
            return null;
        }
    }
}
