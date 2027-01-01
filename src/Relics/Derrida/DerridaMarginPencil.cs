using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【页边铅笔】 (DerridaMarginPencil):
/// At the start of each turn, draw 1 extra card from the bottom of your draw
/// pile, Upgrade it for this combat, and reduce its cost by 1 this turn.
/// At the end of each turn, place the last card you played this turn on the
/// bottom of your draw pile and gain 6 Thorns.
/// </summary>
public sealed class DerridaMarginPencil : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_discountedThisTurn is not null) _discountedThisTurn = new(_discountedThisTurn, _discountedThisTurn.Comparer);
    }

    private DerridaMarginPencilState _state = new();
    private HashSet<CardModel>? _discountedThisTurn;
    private CardModel? _lastPlayedThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/aristotle_category_tablet_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _discountedThisTurn = null;
        _lastPlayedThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _discountedThisTurn = null;
        _lastPlayedThisTurn = null;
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
            _discountedThisTurn = null;
            _lastPlayedThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat
            || combat.DrawPile.Cards.Count == 0
            || !_state.TryClaimTurnStartDraw())
        {
            return;
        }

        CardModel bottom = combat.DrawPile.Cards[^1];
        Flash();
        await CardPileCmd.Add(bottom, PileType.Hand, CardPilePosition.Bottom, this);
        if (bottom.IsUpgradable)
            CardCmd.Upgrade(bottom);
        if (!bottom.EnergyCost.CostsX)
        {
            _discountedThisTurn ??= new(ReferenceEqualityComparer.Instance);
            _discountedThisTurn.Add(bottom);
        }
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(cardPlay.Player, Owner))
            _lastPlayedThisTurn = cardPlay.Card;
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!IsMutable || side != CombatSide.Player || Owner is null
            || !participants.Contains(Owner.Creature)
            || Owner.PlayerCombatState is not { } combat
            || !_state.TryClaimTurnEndEffect())
        {
            return;
        }

        Flash();
        if (_lastPlayedThisTurn is { } last
            && (combat.DiscardPile.Cards.Contains(last) || combat.Hand.Cards.Contains(last)))
        {
            await CardPileCmd.Add(last, PileType.Draw, CardPilePosition.Bottom, this);
        }

        await PowerCmd.Apply<ThornsPower>(
            choiceContext,
            Owner.Creature,
            DerridaMarginPencilState.TurnEndThornsAmount,
            Owner.Creature,
            null);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _discountedThisTurn is null || !_discountedThisTurn.Contains(card))
        {
            return false;
        }
        modifiedCost = Math.Max(0m, cost - 1m);
        return modifiedCost != cost;
    }
}
