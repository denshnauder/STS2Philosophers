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
/// 【桥头路票】 (JamesBridgePass):
/// 每场战斗开始时获得1层缓冲；每当你失去生命或触发缓冲时，立刻抽2张牌并获得8点活力。
/// </summary>
public sealed class JamesBridgePass : RelicModel
{
    private JamesBridgePassState _state = new();
    private bool _triggering;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_question_cup_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _triggering = false;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _triggering = false;
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimCombatStart()) return;

        Flash();
        await PowerCmd.Apply<BufferPower>(
            choiceContext,
            Owner.Creature,
            JamesBridgePassState.CombatStartBuffer,
            Owner.Creature,
            null);
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(creature, Owner.Creature)
            || delta >= 0m || Owner.Creature.CombatState is null)
            return;

        await TriggerRewardAsync(new BlockingPlayerChoiceContext());
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (!IsMutable || Owner is null || power is not BufferPower
            || !ReferenceEquals(power.Owner, Owner.Creature)
            || amount >= 0m || Owner.Creature.CombatState is null)
            return;

        await TriggerRewardAsync(choiceContext);
    }

    private async Task TriggerRewardAsync(PlayerChoiceContext choiceContext)
    {
        if (_triggering || Owner is null) return;
        _triggering = true;
        try
        {
            Flash();
            await CardPileCmd.Draw(choiceContext, JamesBridgePassState.TriggerDraw, Owner);
            await PowerCmd.Apply<VigorPower>(
                choiceContext,
                Owner.Creature,
                JamesBridgePassState.TriggerVigor,
                Owner.Creature,
                null);
        }
        finally
        {
            _triggering = false;
        }
    }
}
