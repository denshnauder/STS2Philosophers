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
/// 【盲杖】 (MerleauPontyBlindCane):
/// Before drawing each turn, look at the top 2 cards of your draw pile and discard any number of them;
/// whenever you discard a card, gain 4 Vigor and 4 Stretch (up to 2 times per turn).
/// </summary>
public sealed class MerleauPontyBlindCane : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private MerleauPontyBlindCaneState _state = new();

    internal int DiscardTriggersThisTurn => _state.DiscardTriggersThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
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
        }
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        await InspectAndDiscardTopAsync(choiceContext, player);
    }

    internal async Task<int> InspectAndDiscardTopAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        IReadOnlyList<CardModel>? preselectedToDiscard = null)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat)
        {
            return 0;
        }

        if (!_state.TryClaimTopCheck())
            return 0;

        List<CardModel> topCards = combat.DrawPile.Cards
            .Take(MerleauPontyBlindCaneState.TopInspectCount)
            .ToList();
        if (topCards.Count == 0)
            return 0;

        List<CardModel> toDiscard;
        if (preselectedToDiscard is not null)
        {
            toDiscard = topCards.Where(c => preselectedToDiscard.Any(p => ReferenceEquals(p, c))).ToList();
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "MERLEAU_PONTY_BLIND_CANE.selectionPrompt"),
                0,
                topCards.Count);
            toDiscard = (await CardSelectCmd.FromSimpleGrid(choiceContext, topCards, Owner, prefs)).ToList();
        }

        if (toDiscard.Count == 0)
            return 0;

        Flash();
        foreach (CardModel card in toDiscard)
        {
            await CardCmd.Discard(choiceContext, card);
        }

        return toDiscard.Count;
    }

    public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (!IsMutable || Owner is null || card.Owner != Owner)
            return;
        if (!_state.TryClaimDiscardTrigger())
            return;

        Flash();
        await PowerCmd.Apply<VigorPower>(
            choiceContext,
            Owner.Creature,
            MerleauPontyBlindCaneState.VigorPerDiscard,
            Owner.Creature,
            null);
        await PowerCmd.Apply<StretchPower>(
            choiceContext,
            Owner.Creature,
            MerleauPontyBlindCaneState.StretchPerDiscard,
            Owner.Creature,
            null);
    }
}
