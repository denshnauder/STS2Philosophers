using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【夜省蜡板】 (SenecaEveningTablet):
/// 每回合结束时，若你手牌中恰好剩余1张牌，将其在本场战斗中升级、保留至下回合，
/// 并使你获得2层再生与6层覆甲。
/// </summary>
public sealed class SenecaEveningTablet : RelicModel
{
    private SenecaEveningTabletState _state = new();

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

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (Owner.PlayerCombatState is not { } combat || combat.Hand.Cards.Count != 1) return;
        if (!_state.TryClaimEndOfTurn()) return;

        CardModel remaining = combat.Hand.Cards[0];
        Flash();
        if (remaining.IsUpgradable) CardCmd.Upgrade(remaining);
        remaining.GiveSingleTurnRetain();
        await PowerCmd.Apply<RegenPower>(
            choiceContext, Owner.Creature, SenecaEveningTabletState.EndOfTurnRegen, Owner.Creature, null);
        await PowerCmd.Apply<PlatingPower>(
            choiceContext, Owner.Creature, SenecaEveningTabletState.EndOfTurnPlating, Owner.Creature, null);
    }
}
