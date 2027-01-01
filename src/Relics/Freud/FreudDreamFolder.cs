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
/// 【梦稿夹】 (FreudDreamFolder):
/// At the end of each turn, randomly press 1 card from your discard pile;
/// at the start of next turn, reveal it: add it to hand at 0 cost this turn,
/// or Exhaust it for this combat and draw 2 cards.
/// </summary>
public sealed class FreudDreamFolder : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private FreudDreamFolderState _state = new();
    private CardModel? _pressedCard;
    private CardModel? _freeCardThisTurn;

    internal CardModel? PressedCard => _pressedCard;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _pressedCard = null;
        _freeCardThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _pressedCard = null;
        _freeCardThisTurn = null;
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
            _freeCardThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!IsMutable || side != CombatSide.Player || Owner is null
            || !participants.Contains(Owner.Creature)
            || Owner.PlayerCombatState is not { } combat)
        {
            return Task.CompletedTask;
        }

        _freeCardThisTurn = null;

        if (_pressedCard is null && combat.DiscardPile.Cards.Count > 0)
        {
            List<CardModel> discard = combat.DiscardPile.Cards.ToList();
            int index = Owner.RunState?.Rng?.CombatCardSelection is { } rng
                ? rng.NextInt(discard.Count)
                : 0;
            CardModel picked = discard[Math.Clamp(index, 0, discard.Count - 1)];
            Flash();
            combat.DiscardPile.RemoveInternal(picked);
            _pressedCard = picked;
            _state.RecordPressedCard();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await ResolvePressedCardAsync(choiceContext, player);
    }

    internal async Task<bool> ResolvePressedCardAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        bool? preselectedTakeToHand = null)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || _pressedCard is not { } revealed || !_state.TryClaimReveal())
        {
            return false;
        }

        _pressedCard = null;
        bool takeToHand;
        if (preselectedTakeToHand.HasValue)
        {
            takeToHand = preselectedTakeToHand.Value;
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "FREUD_DREAM_FOLDER.selectionPrompt"), 0, 1);
            CardModel? picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, [revealed], Owner, prefs)).FirstOrDefault();
            takeToHand = picked is not null;
        }

        Flash();
        if (takeToHand)
        {
            await CardPileCmd.Add(revealed, PileType.Hand, CardPilePosition.Bottom, this);
            if (!revealed.EnergyCost.CostsX)
                _freeCardThisTurn = revealed;
            return true;
        }

        await CardPileCmd.Add(revealed, PileType.Exhaust, CardPilePosition.Bottom, this);
        await CardPileCmd.Draw(choiceContext, FreudDreamFolderState.ExhaustDrawCount, Owner);
        return false;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeCardThisTurn is null || !ReferenceEquals(card, _freeCardThisTurn))
        {
            return false;
        }

        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
