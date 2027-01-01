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
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【退货凭单】 (SchopenhauerReturnReceipt):
/// 每回合结束时，若你本回合未打出攻击牌，获得2层再生与6层覆甲；
/// 每当你受到来自敌方的伤害时，对攻击者施加1层虚弱并使其受到6点荆棘反伤。
/// </summary>
public sealed class SchopenhauerReturnReceipt : RelicModel
{
    private SchopenhauerReturnReceiptState _state = new();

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

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(cardPlay.Player, Owner)
            && cardPlay.Card.Type == CardType.Attack)
        {
            _state.RecordAttackPlayed();
        }
        return Task.CompletedTask;
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimEndOfTurnReward()) return;

        Flash();
        await PowerCmd.Apply<RegenPower>(
            choiceContext, Owner.Creature, SchopenhauerReturnReceiptState.EndOfTurnRegen, Owner.Creature, null);
        await PowerCmd.Apply<PlatingPower>(
            choiceContext, Owner.Creature, SchopenhauerReturnReceiptState.EndOfTurnPlating, Owner.Creature, null);
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(target, Owner.Creature)
            || dealer is not { IsEnemy: true, IsAlive: true }
            || result.TotalDamage <= 0)
            return;

        Flash();
        await PowerCmd.Apply<WeakPower>(
            choiceContext, dealer, SchopenhauerReturnReceiptState.CounterWeak, Owner.Creature, null);
        await CreatureCmd.Damage(
            choiceContext, dealer, SchopenhauerReturnReceiptState.CounterThornsDamage, ValueProp.Unpowered, null, null);
    }
}
