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

namespace STS2Philosophers;

/// <summary>
/// 【工时打孔卡】 (HorkheimerPunchCard):
/// 每回合结束时，若你手牌中仍有未打出的攻击牌或技能牌，将其中随机1张在本场战斗中升级并保留至下回合，且你获得5层覆甲。
/// </summary>
public sealed class HorkheimerPunchCard : RelicModel
{
    private HorkheimerPunchCardState _state = new();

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
        {
            _state.BeginTurn();
        }
        return Task.CompletedTask;
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat)
            return;

        List<CardModel> candidates = combat.Hand.Cards
            .Where(c => c.Type is CardType.Attack or CardType.Skill)
            .ToList();
        if (candidates.Count == 0 || !_state.TryClaimTurnEnd())
            return;

        int idx = Owner.RunState?.Rng.CombatCardSelection.NextInt(candidates.Count) ?? 0;
        CardModel picked = candidates[Math.Clamp(idx, 0, candidates.Count - 1)];

        Flash();
        if (picked.IsUpgradable)
            CardCmd.Upgrade(picked);
        picked.GiveSingleTurnRetain();
        await PowerCmd.Apply<PlatingPower>(
            choiceContext,
            Owner.Creature,
            HorkheimerPunchCardState.PlatingAmount,
            Owner.Creature,
            null);
    }
}
