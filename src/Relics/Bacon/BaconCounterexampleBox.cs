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
/// 【反例匣】 (BaconCounterexampleBox):
/// 每回合开始抽牌前，检视抽牌堆顶的3张牌，将其中1张加入手中、1张弃置、1张放回堆顶；
/// 若加入手中与弃置的牌类型不同，获得5点活力与5点拉伸。
/// </summary>
public sealed class BaconCounterexampleBox : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private BaconCounterexampleBoxState _state = new();

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/rousseau_uncarved_stone.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/rousseau_uncarved_stone_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/rousseau_uncarved_stone.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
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

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat
            || !_state.TryClaimTurnDraw())
            return;

        List<CardModel> topCards = combat.DrawPile.Cards
            .Take(BaconCounterexampleBoxState.InspectCount)
            .ToList();
        if (topCards.Count == 0)
            return;

        Flash();
        CardModel toHand;
        if (topCards.Count == 1)
        {
            toHand = topCards[0];
        }
        else
        {
            var handPrefs = new CardSelectorPrefs(
                new LocString("relics", "BACON_COUNTEREXAMPLE_BOX.handPrompt"), 1);
            toHand = (await CardSelectCmd.FromSimpleGrid(choiceContext, topCards, Owner, handPrefs)).FirstOrDefault()
                ?? topCards[0];
        }

        await CardPileCmd.Add(toHand, PileType.Hand);
        List<CardModel> remaining = topCards.Where(c => !ReferenceEquals(c, toHand)).ToList();
        if (remaining.Count == 0)
            return;

        CardModel toDiscard;
        if (remaining.Count == 1)
        {
            toDiscard = remaining[0];
        }
        else
        {
            var discardPrefs = new CardSelectorPrefs(
                new LocString("relics", "BACON_COUNTEREXAMPLE_BOX.discardPrompt"), 1);
            toDiscard = (await CardSelectCmd.FromSimpleGrid(choiceContext, remaining, Owner, discardPrefs)).FirstOrDefault()
                ?? remaining[0];
        }

        await CardCmd.Discard(choiceContext, toDiscard);
        CardModel? toTop = remaining.FirstOrDefault(c => !ReferenceEquals(c, toDiscard));
        if (toTop is not null)
        {
            await CardPileCmd.Add(toTop, PileType.Draw, CardPilePosition.Top);
        }

        if (BaconCounterexampleBoxState.ShouldGrantDifferentTypeBonus((int)toHand.Type, (int)toDiscard.Type))
        {
            await PowerCmd.Apply<VigorPower>(
                choiceContext,
                Owner.Creature,
                BaconCounterexampleBoxState.VigorAmount,
                Owner.Creature,
                null);
            await PowerCmd.Apply<StretchPower>(
                choiceContext,
                Owner.Creature,
                BaconCounterexampleBoxState.StretchAmount,
                Owner.Creature,
                null);
        }
    }
}
