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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【自订规尺】 (FichteSelfPositedRuler):
/// At combat start, gain 4 Plating. At the end of each turn, if you manually played
/// no more than 3 cards this turn, gain 3 Plating and choose 1 card from your discard pile
/// to add to your hand (Retained with 0 cost next turn).
/// </summary>
public sealed class FichteSelfPositedRuler : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private FichteSelfPositedRulerState _state = new();
    private HashSet<CardPlay>? _callbacks;
    private CardModel? _pendingFreeNextTurn;
    private CardModel? _freeThisTurn;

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
        _pendingFreeNextTurn = null;
        _freeThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        _pendingFreeNextTurn = null;
        _freeThisTurn = null;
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
            _freeThisTurn = _pendingFreeNextTurn;
            _pendingFreeNextTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimOpening()) return;

        Flash();
        await PowerCmd.Apply<PlatingPower>(
            choiceContext,
            Owner.Creature,
            FichteSelfPositedRulerState.OpeningPlating,
            Owner.Creature,
            null);
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner) || cardPlay.IsAutoPlay)
            return Task.CompletedTask;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (_callbacks.Add(cardPlay))
            _state.RecordManualPlay();
        return Task.CompletedTask;
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        await HandleEndTurnBonusAsync(choiceContext, player);
    }

    internal async Task<CardModel?> HandleEndTurnBonusAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselectedFromDiscard = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner))
            return null;
        if (!_state.TryClaimEndTurnBonus())
            return null;

        Flash();
        await PowerCmd.Apply<PlatingPower>(
            choiceContext,
            Owner.Creature,
            FichteSelfPositedRulerState.EndTurnPlating,
            Owner.Creature,
            null);

        if (skipSelection || Owner.PlayerCombatState is not { } combat || combat.DiscardPile.Cards.Count == 0)
            return null;

        List<CardModel> candidates = combat.DiscardPile.Cards.ToList();
        CardModel? selected;
        if (preselectedFromDiscard is not null)
        {
            selected = candidates.FirstOrDefault(c => ReferenceEquals(c, preselectedFromDiscard));
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "FICHTE_SELF_POSITED_RULER.selectionPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).FirstOrDefault();
        }

        if (selected is null) return null;

        await CardPileCmd.Add(selected, PileType.Hand, CardPilePosition.Bottom, this);
        selected.GiveSingleTurnRetain();
        if (!selected.EnergyCost.CostsX)
            _pendingFreeNextTurn = selected;
        return selected;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeThisTurn is null || !ReferenceEquals(card, _freeThisTurn))
        {
            return false;
        }
        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
