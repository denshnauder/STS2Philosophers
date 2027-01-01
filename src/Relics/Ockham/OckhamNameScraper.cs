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
/// 【刮名刀】 (OckhamNameScraper):
/// At combat start, you may choose up to 3 cards to temporarily remove from your
/// combat piles for this combat. At the start of each turn, if your total cards
/// in Hand + Draw Pile + Discard Pile is at most 15, gain 5 Plating and 6 Vigor.
/// </summary>
public sealed class OckhamNameScraper : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        _temporarilyRemoved = new(_temporarilyRemoved);
    }

    private OckhamNameScraperState _state = new();
    private List<CardModel> _temporarilyRemoved = [];

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/aristotle_category_tablet_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _temporarilyRemoved.Clear();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _temporarilyRemoved.Clear();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
            _state.BeginTurn();
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        await HandleCombatStartTrimAsync(choiceContext, player);
    }

    internal async Task<int> HandleCombatStartTrimAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        IReadOnlyList<CardModel>? preselected = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat
            || combat.DrawPile.Cards.Count == 0
            || !_state.TryClaimCombatStartTrim())
        {
            return 0;
        }

        if (skipSelection)
            return 0;

        List<CardModel> candidates = combat.DrawPile.Cards.ToList();
        List<CardModel> selected;
        if (preselected is not null)
        {
            selected = preselected
                .Where(c => candidates.Contains(c))
                .Take(OckhamNameScraperState.MaxTrimCards)
                .ToList();
        }
        else
        {
            int max = Math.Min(OckhamNameScraperState.MaxTrimCards, candidates.Count);
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "OCKHAM_NAME_SCRAPER.selectionPrompt"), 0, max);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs))
                .Take(OckhamNameScraperState.MaxTrimCards)
                .ToList();
        }

        int removed = 0;
        foreach (CardModel card in selected)
        {
            if (combat.DrawPile.Cards.Contains(card))
            {
                combat.DrawPile.RemoveInternal(card);
                _temporarilyRemoved.Add(card);
                removed++;
            }
        }
        if (removed > 0)
            Flash();
        return removed;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat)
        {
            return;
        }

        int total = combat.Hand.Cards.Count + combat.DrawPile.Cards.Count + combat.DiscardPile.Cards.Count;
        if (!_state.TryClaimTurnStartBonus(total))
            return;

        Flash();
        await PowerCmd.Apply<PlatingPower>(
            choiceContext,
            Owner.Creature,
            OckhamNameScraperState.TurnPlatingAmount,
            Owner.Creature,
            null);
        await PowerCmd.Apply<VigorPower>(
            choiceContext,
            Owner.Creature,
            OckhamNameScraperState.TurnVigorAmount,
            Owner.Creature,
            null);
    }
}
