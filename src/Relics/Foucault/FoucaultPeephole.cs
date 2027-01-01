using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【瞭望孔】 (FoucaultPeephole):
/// 每回合开始时，每有1名意图攻击的敌人，你获得4层覆甲；
/// 每有1名非攻击意图的敌人，你获得4点活力并抽1张牌（每回合至多因此抽2张）。
/// </summary>
public sealed class FoucaultPeephole : RelicModel
{
    private FoucaultPeepholeState _state = new();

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
            || Owner.Creature.CombatState is not { } cs)
            return;

        int attacking = 0;
        int nonAttacking = 0;
        foreach (Creature enemy in cs.Enemies)
        {
            if (!enemy.IsAlive) continue;
            bool intendsAttack = enemy.Monster?.NextMove?.Intents.Any(i => i.IntentType == IntentType.Attack) == true;
            if (intendsAttack) attacking++;
            else nonAttacking++;
        }

        (decimal plating, decimal vigor, int draw) = _state.EvaluateTurnStart(attacking, nonAttacking);
        if (plating <= 0m && vigor <= 0m && draw <= 0)
            return;

        Flash();
        if (plating > 0m)
        {
            await PowerCmd.Apply<PlatingPower>(
                choiceContext,
                Owner.Creature,
                plating,
                Owner.Creature,
                null);
        }
        if (vigor > 0m)
        {
            await PowerCmd.Apply<VigorPower>(
                choiceContext,
                Owner.Creature,
                vigor,
                Owner.Creature,
                null);
        }
        if (draw > 0)
        {
            await CardPileCmd.Draw(choiceContext, draw, Owner);
        }
    }
}
