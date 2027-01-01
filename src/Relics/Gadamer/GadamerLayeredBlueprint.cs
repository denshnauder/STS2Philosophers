using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【双层图纸】 (GadamerLayeredBlueprint):
/// At combat start, draw 1 from top and 1 from bottom of draw pile;
/// first time each turn you play a 2nd distinct CardType, add an upgraded 0-cost Exhaust copy
/// of the earliest card in your discard pile into your hand.
/// </summary>
public sealed class GadamerLayeredBlueprint : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private GadamerLayeredBlueprintState _state = new();
    private CardModel? _freeCopyThisTurn;

    internal CardModel? FreeCopyThisTurn => _freeCopyThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _freeCopyThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _freeCopyThisTurn = null;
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
            _freeCopyThisTurn = null;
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
            _freeCopyThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat)
        {
            return;
        }

        if (!_state.TryClaimOpeningDraw())
            return;

        if (combat.DrawPile.Cards.Count == 0)
            return;

        Flash();
        // Draw 1 from top of draw pile.
        await CardPileCmd.Draw(choiceContext, 1m, Owner);

        // Draw 1 from bottom of draw pile if any card remains.
        if (combat.DrawPile.Cards.Count > 0)
        {
            CardModel bottom = combat.DrawPile.Cards[^1];
            await CardPileCmd.Add(bottom, PileType.Hand, CardPilePosition.Bottom, this);
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Card.Owner != Owner
            || Owner.PlayerCombatState is not { } combat
            || Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        if (!_state.ObserveCardTypePlayed((int)cardPlay.Card.Type))
            return;

        CardModel? earliest = combat.DiscardPile.Cards.FirstOrDefault();
        if (earliest is null)
            return;

        Flash();
        CardModel copy = combatState.CreateCard(earliest.CanonicalInstance, Owner);
        if (copy.IsUpgradable)
            CardCmd.Upgrade(copy);
        CardCmd.ApplyKeyword(copy, CardKeyword.Exhaust);
        await CardPileCmd.Add(copy, PileType.Hand, CardPilePosition.Bottom, this);
        if (!copy.EnergyCost.CostsX)
            _freeCopyThisTurn = copy;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeCopyThisTurn is null || !ReferenceEquals(card, _freeCopyThisTurn))
        {
            return false;
        }

        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
