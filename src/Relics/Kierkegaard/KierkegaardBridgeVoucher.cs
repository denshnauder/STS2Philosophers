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
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【渡桥押票】 (KierkegaardBridgeVoucher):
/// 每回合开始抽牌前，可押注抽牌堆顶牌是攻击牌或非攻击牌；
/// 猜中则该牌在本场战斗中升级、本回合耗能变为0并使你获得6点活力；猜错则获得6点拉伸。
/// </summary>
public sealed class KierkegaardBridgeVoucher : RelicModel
{
    private KierkegaardBridgeVoucherState _state = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_balance_weight.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_balance_weight_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_balance_weight.svg";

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
            _state.BeginTurn();
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimWager()) return;
        if (Owner.PlayerCombatState is not { } combat || combat.DrawPile.Cards.Count == 0) return;
        if (Owner.Creature.CombatState is not CombatState cs) return;

        CardModel attackOption = cs.CreateCard(ModelDb.Card<StrikeIronclad>(), Owner);
        CardModel nonAttackOption = cs.CreateCard(ModelDb.Card<DefendIronclad>(), Owner);
        var prefs = new CardSelectorPrefs(
            new LocString("relics", "KIERKEGAARD_BRIDGE_VOUCHER.wagerPrompt"), 0, 1);
        CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
            choiceContext, [attackOption, nonAttackOption], Owner, prefs)).FirstOrDefault();
        if (picked is null) return;

        CardModel topCard = combat.DrawPile.Cards[0];
        bool betAttack = ReferenceEquals(picked, attackOption);
        bool actualAttack = topCard.Type == CardType.Attack;

        Flash();
        if (betAttack == actualAttack)
        {
            if (topCard.IsUpgradable) CardCmd.Upgrade(topCard);
            topCard.EnergyCost.SetThisTurn(0);
            await PowerCmd.Apply<VigorPower>(
                choiceContext, Owner.Creature, KierkegaardBridgeVoucherState.CorrectVigor, Owner.Creature, null);
        }
        else
        {
            await PowerCmd.Apply<StretchPower>(
                choiceContext, Owner.Creature, KierkegaardBridgeVoucherState.WrongStretch, Owner.Creature, null);
        }
    }
}
