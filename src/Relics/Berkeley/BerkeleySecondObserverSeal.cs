using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【第二枚观测印】 (BerkeleySecondObserverSeal):
/// At the start of each combat, gain 2 Buffer.
/// At the end of each turn, you may choose up to 2 cards in your hand to Retain until next turn,
/// reducing their Energy cost by 1 next turn.
/// </summary>
public sealed class BerkeleySecondObserverSeal : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_pendingNextTurnDiscount is not null) _pendingNextTurnDiscount = new(_pendingNextTurnDiscount, _pendingNextTurnDiscount.Comparer);
        if (_activeDiscountThisTurn is not null) _activeDiscountThisTurn = new(_activeDiscountThisTurn, _activeDiscountThisTurn.Comparer);
    }

    private BerkeleySecondObserverSealState _state = new();
    private HashSet<CardModel>? _pendingNextTurnDiscount;
    private HashSet<CardModel>? _activeDiscountThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _pendingNextTurnDiscount = null;
        _activeDiscountThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _pendingNextTurnDiscount = null;
        _activeDiscountThisTurn = null;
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
            _activeDiscountThisTurn = _pendingNextTurnDiscount;
            _pendingNextTurnDiscount = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimOpening()) return;

        Flash();
        await PowerCmd.Apply<BufferPower>(
            choiceContext,
            Owner.Creature,
            BerkeleySecondObserverSealState.OpeningBuffer,
            Owner.Creature,
            null);
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        await HandleRetainAndDiscountAsync(choiceContext, player);
    }

    internal async Task<IReadOnlyList<CardModel>> HandleRetainAndDiscountAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        IReadOnlyList<CardModel>? preselectedCards = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || !_state.TryClaimRetainWindow() || skipSelection)
        {
            return Array.Empty<CardModel>();
        }
        if (Owner.PlayerCombatState is not { } combat || combat.Hand.Cards.Count == 0)
            return Array.Empty<CardModel>();

        List<CardModel> candidates = combat.Hand.Cards.ToList();
        List<CardModel> selected;
        if (preselectedCards is not null)
        {
            selected = preselectedCards
                .Where(c => candidates.Any(h => ReferenceEquals(h, c)))
                .Take(BerkeleySecondObserverSealState.MaxRetainSelect)
                .ToList();
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "BERKELEY_SECOND_OBSERVER_SEAL.selectionPrompt"),
                0,
                BerkeleySecondObserverSealState.MaxRetainSelect);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).ToList();
        }

        if (selected.Count == 0) return Array.Empty<CardModel>();

        Flash();
        _pendingNextTurnDiscount ??= new(ReferenceEqualityComparer.Instance);
        foreach (CardModel card in selected)
        {
            card.GiveSingleTurnRetain();
            if (!card.EnergyCost.CostsX)
                _pendingNextTurnDiscount.Add(card);
        }
        return selected;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _activeDiscountThisTurn is null || !_activeDiscountThisTurn.Contains(card))
        {
            return false;
        }
        modifiedCost = Math.Max(0m, cost - BerkeleySecondObserverSealState.NextTurnCostReduction);
        return modifiedCost != cost;
    }
}
