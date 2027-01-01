using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

/// <summary>
/// 【同席入学证】 (WollstonecraftCoSeatPass):
/// 每次卡牌奖励中的所有候选牌均已升级；每回合你首次打出未升级的牌时，将其在本场战斗中升级并抽1张牌。
/// </summary>
public sealed class WollstonecraftCoSeatPass : RelicModel
{
    private WollstonecraftCoSeatPassState _state = new();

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

    public override decimal ModifyCardRewardUpgradeOdds(Player player, CardModel card, decimal odds)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner))
            return odds;

        return 1m;
    }

    public override bool TryModifyCardRewardOptionsLate(
        Player player,
        List<CardCreationResult> cardRewardOptions,
        CardCreationOptions creationOptions)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || creationOptions.Flags.HasFlag(CardCreationFlags.NoModifyHooks))
            return false;

        bool modified = false;
        foreach (CardCreationResult option in cardRewardOptions)
        {
            if (option.Card.IsUpgradable)
            {
                CardCmd.Upgrade(option.Card);
                modified = true;
            }
        }

        return modified;
    }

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
        {
            _state.BeginTurn();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Card.Owner != Owner)
            return;

        if (!_state.TryClaimFirstUnupgradedPlay(cardPlay.Card.IsUpgraded))
            return;

        Flash();
        if (cardPlay.Card.IsUpgradable)
        {
            CardCmd.Upgrade(cardPlay.Card);
        }

        await CardPileCmd.Draw(choiceContext, WollstonecraftCoSeatPassState.DrawAmount, Owner);
    }
}
