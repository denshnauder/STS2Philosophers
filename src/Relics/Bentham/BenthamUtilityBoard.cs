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
/// 【总数筹盘】 (BenthamUtilityBoard):
/// 每回合开始时，场上每有1名角色（含你与所有敌人），你获得2点活力与2点拉伸；
/// 每回合结束时，若你的生命值高于任意敌人的当前生命，获得5层覆甲。
/// </summary>
public sealed class BenthamUtilityBoard : RelicModel
{
    private BenthamUtilityBoardState _state = new();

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

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimTurnStart()) return;
        if (Owner.Creature.CombatState is not { } combat) return;

        int characterCount = 1 + combat.Enemies.Count(e => e.IsAlive);
        Flash();
        await PowerCmd.Apply<VigorPower>(
            choiceContext, Owner.Creature, characterCount * BenthamUtilityBoardState.VigorPerCharacter, Owner.Creature, null);
        await PowerCmd.Apply<StretchPower>(
            choiceContext, Owner.Creature, characterCount * BenthamUtilityBoardState.StretchPerCharacter, Owner.Creature, null);
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimEndOfTurn()) return;
        if (Owner.Creature.CombatState is not { } combat) return;

        bool higherThanAnyEnemy = combat.Enemies.Any(e => e.IsAlive && Owner.Creature.CurrentHp > e.CurrentHp);
        if (!higherThanAnyEnemy) return;

        Flash();
        await PowerCmd.Apply<PlatingPower>(
            choiceContext, Owner.Creature, BenthamUtilityBoardState.EndOfTurnPlating, Owner.Creature, null);
    }
}
