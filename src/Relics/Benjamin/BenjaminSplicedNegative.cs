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
/// 【剪接底片】 (BenjaminSplicedNegative):
/// 每回合结束时，可从弃牌堆中最后进入的3张牌里选1张置于抽牌堆顶并使其在本场战斗中升级，下回合开始时获得5点拉伸。
/// </summary>
public sealed class BenjaminSplicedNegative : RelicModel
{
    private BenjaminSplicedNegativeState _state = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
    }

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

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || !_state.TryConsumeNextTurnStretch())
            return;

        Flash();
        await PowerCmd.Apply<StretchPower>(
            choiceContext,
            Owner.Creature,
            BenjaminSplicedNegativeState.NextTurnStretchAmount,
            Owner.Creature,
            null);
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat
            || !_state.TryClaimTurnEnd())
            return;

        IReadOnlyList<CardModel> discard = combat.DiscardPile.Cards;
        if (discard.Count == 0)
            return;

        List<CardModel> recent = discard
            .Skip(Math.Max(0, discard.Count - BenjaminSplicedNegativeState.RecentDiscardWindow))
            .ToList();

        var prefs = new CardSelectorPrefs(
            new LocString("relics", "BENJAMIN_SPLICED_NEGATIVE.selectionPrompt"), 0, 1);
        CardModel? picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, recent, Owner, prefs)).FirstOrDefault();
        if (picked is null)
            return;

        Flash();
        await CardPileCmd.Add(picked, PileType.Draw, CardPilePosition.Top);
        if (picked.IsUpgradable)
            CardCmd.Upgrade(picked);
        _state.ArmNextTurnStretch();
    }
}
