using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【改刻的价签】 (NietzscheRecarvedPriceTag):
/// 商店中所有卡牌与遗物的价格降低25%；
/// 战斗中每回合你首次打出一张原耗能为0或1的攻击牌时，对目标施加1层易伤并使你获得6点活力。
/// </summary>
public sealed class NietzscheRecarvedPriceTag : RelicModel
{
    private NietzscheRecarvedPriceTagState _state = new();
    private HashSet<CardPlay>? _callbacks;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/rousseau_uncarved_stone.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/rousseau_uncarved_stone_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/rousseau_uncarved_stone.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal originalPrice)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner))
            return originalPrice;

        if (entry is MerchantCardEntry or MerchantRelicEntry)
            return NietzscheRecarvedPriceTagState.DiscountPrice(originalPrice);

        return originalPrice;
    }

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
        _callbacks = null;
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

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        CardModel card = cardPlay.Card;
        if (!_state.TryClaimLowCostAttack(
            card.Type == CardType.Attack,
            card.EnergyCost.CostsX,
            card.EnergyCost.Canonical))
        {
            return;
        }

        Flash();
        if (cardPlay.Target is { IsAlive: true } target && target.Side != Owner.Creature.Side)
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                target,
                NietzscheRecarvedPriceTagState.VulnerableAmount,
                Owner.Creature,
                null);
        }
        else if (Owner.Creature.CombatState is { } cs)
        {
            foreach (Creature enemy in cs.HittableEnemies.Where(e => e.IsAlive).ToArray())
            {
                await PowerCmd.Apply<VulnerablePower>(
                    choiceContext,
                    enemy,
                    NietzscheRecarvedPriceTagState.VulnerableAmount,
                    Owner.Creature,
                    null);
            }
        }

        await PowerCmd.Apply<VigorPower>(
            choiceContext,
            Owner.Creature,
            NietzscheRecarvedPriceTagState.VigorAmount,
            Owner.Creature,
            null);
    }
}
