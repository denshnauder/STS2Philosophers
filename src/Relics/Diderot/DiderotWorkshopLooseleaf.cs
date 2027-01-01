using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【工坊散页】 (DiderotWorkshopLooseleaf):
/// 每个商店可支付15金币永久升级牌组中1张普通牌；
/// 战斗中你牌组里每有3张已升级的普通牌，每回合开始时获得2层覆甲与2点活力。
/// </summary>
public sealed class DiderotWorkshopLooseleaf : RelicModel
{
    private DiderotWorkshopLooseleafState _state = new();
    private AbstractRoom? _offeredMerchantRoom;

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

    public override async Task AfterRoomEntered(AbstractRoom room)
    {
        if (!IsMutable || Owner is null || room is not MerchantRoom || ReferenceEquals(_offeredMerchantRoom, room))
            return;

        _offeredMerchantRoom = room;
        if (Owner.Gold < DiderotWorkshopLooseleafState.ShopUpgradeCost)
            return;

        List<CardModel> commons = Owner.Deck.Cards
            .Where(c => c.Rarity == CardRarity.Common && c.IsUpgradable)
            .ToList();
        if (commons.Count == 0)
            return;

        var prefs = new CardSelectorPrefs(
            new LocString("relics", "DIDEROT_WORKSHOP_LOOSELEAF.shopUpgradePrompt"), 0, 1);
        CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
            new BlockingPlayerChoiceContext(), commons, Owner, prefs)).FirstOrDefault();
        if (picked is null || Owner.Gold < DiderotWorkshopLooseleafState.ShopUpgradeCost)
            return;

        Flash();
        await PlayerCmd.LoseGold(DiderotWorkshopLooseleafState.ShopUpgradeCost, Owner, GoldLossType.Spent);
        CardCmd.Upgrade(picked);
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
            _state.BeginTurn();
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || !_state.TryClaimTurnStart())
            return;

        int upgradedCommons = Owner.Deck.Cards.Count(c => c.Rarity == CardRarity.Common && c.IsUpgraded);
        (decimal plating, decimal vigor) = DiderotWorkshopLooseleafState.ComputeTurnStartBonus(upgradedCommons);
        if (plating <= 0m && vigor <= 0m)
            return;

        Flash();
        if (plating > 0m)
        {
            await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, plating, Owner.Creature, null);
        }
        if (vigor > 0m)
        {
            await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, vigor, Owner.Creature, null);
        }
    }
}
