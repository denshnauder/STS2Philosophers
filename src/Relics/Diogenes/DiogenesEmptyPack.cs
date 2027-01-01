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
/// 【空行囊】 (DiogenesEmptyPack):
/// 你每空出1个药水栏位，每回合开始时获得3层覆甲与3点活力；
/// 若你的药水栏全空，每回合开始额外抽1张牌。
/// </summary>
public sealed class DiogenesEmptyPack : RelicModel
{
    private DiogenesEmptyPackState _state = new();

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

        int emptySlots = Owner.PotionSlots.Count(slot => slot is null);
        bool allEmpty = Owner.MaxPotionCount > 0 && emptySlots == Owner.MaxPotionCount;
        if (emptySlots <= 0 && !allEmpty) return;

        Flash();
        if (emptySlots > 0)
        {
            await PowerCmd.Apply<PlatingPower>(
                choiceContext, Owner.Creature, emptySlots * DiogenesEmptyPackState.PlatingPerEmptySlot, Owner.Creature, null);
            await PowerCmd.Apply<VigorPower>(
                choiceContext, Owner.Creature, emptySlots * DiogenesEmptyPackState.VigorPerEmptySlot, Owner.Creature, null);
        }
        if (allEmpty)
        {
            await CardPileCmd.Draw(choiceContext, DiogenesEmptyPackState.AllEmptyDraw, Owner);
        }
    }
}
