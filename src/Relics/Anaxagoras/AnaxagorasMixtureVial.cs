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
/// 【混合物样瓶】 (AnaxagorasMixtureVial):
/// At the start of each turn before drawing, inspect the top 5 cards of your Draw Pile,
/// choose 1 card of the least frequent card type among them to add to your Hand (costs 0 this turn),
/// leaving the rest in their original order.
/// </summary>
public sealed class AnaxagorasMixtureVial : RelicModel
{
    private AnaxagorasMixtureVialState _state = new();
    private CardModel? _freeCardThisTurn;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/heraclitus_lyre_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _freeCardThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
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

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimPreDraw()) return;

        IReadOnlyList<CardModel>? drawCards = Owner.PlayerCombatState?.DrawPile.Cards;
        if (drawCards is null || drawCards.Count == 0) return;

        CardModel[] top = drawCards.Take(AnaxagorasMixtureVialState.InspectCount).ToArray();
        var grouped = top.GroupBy(c => c.Type).ToArray();
        int minCount = grouped.Min(g => g.Count());
        HashSet<CardType> rarestTypes = grouped
            .Where(g => g.Count() == minCount)
            .Select(g => g.Key)
            .ToHashSet();

        List<CardModel> candidates = top.Where(c => rarestTypes.Contains(c.Type)).ToList();
        if (candidates.Count == 0) return;

        Flash();
        CardModel? picked;
        if (candidates.Count == 1)
        {
            picked = candidates[0];
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "ANAXAGORAS_MIXTURE_VIAL.selectPrompt"), 1);
            picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).FirstOrDefault();
        }

        if (picked is not null)
        {
            await CardPileCmd.Add(picked, PileType.Hand);
            if (!picked.EnergyCost.CostsX)
                _freeCardThisTurn = picked;
        }
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeCardThisTurn is null || !ReferenceEquals(card, _freeCardThisTurn))
            return false;
        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
