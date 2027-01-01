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

namespace STS2Philosophers;

/// <summary>
/// 【悬置夹】 (HusserlEpocheClip):
/// At the start of each turn, you may select 1 card from your hand to clip and immediately draw 1 card.
/// At the start of next turn, return that card to your hand, Upgrade it for this combat,
/// and set its Energy cost to 0 this turn.
/// </summary>
public sealed class HusserlEpocheClip : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private HusserlEpocheClipState _state = new();
    private CardModel? _clippedCard;
    private CardModel? _freeReturnedCardThisTurn;

    internal CardModel? ClippedCard => _clippedCard;
    internal CardModel? FreeReturnedCardThisTurn => _freeReturnedCardThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _clippedCard = null;
        _freeReturnedCardThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _clippedCard = null;
        _freeReturnedCardThisTurn = null;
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
            _freeReturnedCardThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _freeReturnedCardThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await HandleTurnStartClipFlowAsync(choiceContext, player);
    }

    internal async Task<CardModel?> HandleTurnStartClipFlowAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselectedToClip = null,
        bool skipClip = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat)
        {
            return null;
        }

        // 1. Return previously clipped card, upgrade it for this combat, and set cost 0 this turn.
        if (_clippedCard is { } returned && _state.TryReleaseClippedCard())
        {
            _clippedCard = null;
            Flash();
            if (returned.IsUpgradable)
                CardCmd.Upgrade(returned);
            await CardPileCmd.Add(returned, PileType.Hand, CardPilePosition.Bottom, this);
            if (!returned.EnergyCost.CostsX)
                _freeReturnedCardThisTurn = returned;
        }

        // 2. Optionally clip 1 hand card and immediately draw 1 card.
        if (skipClip || combat.Hand.Cards.Count == 0 || !_state.TryClaimClipWindow())
            return null;

        List<CardModel> handCards = combat.Hand.Cards.ToList();
        CardModel? selected;
        if (preselectedToClip is not null)
        {
            selected = handCards.FirstOrDefault(c => ReferenceEquals(c, preselectedToClip));
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "HUSSERL_EPOCHE_CLIP.selectionPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, handCards, Owner, prefs)).FirstOrDefault();
        }

        if (selected is null) return null;

        Flash();
        combat.Hand.RemoveInternal(selected);
        _clippedCard = selected;
        _state.RecordClippedCard();
        await CardPileCmd.Draw(choiceContext, 1m, Owner);
        return selected;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeReturnedCardThisTurn is null || !ReferenceEquals(card, _freeReturnedCardThisTurn))
        {
            return false;
        }
        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
